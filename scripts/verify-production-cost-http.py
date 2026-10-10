"""Real MVC costing checks on a disposable LocalDB database; run after dotnet build."""
import os
import re
import socket
import subprocess
import tempfile
import time
import urllib.error
import urllib.parse
import urllib.request
import uuid
from decimal import Decimal
from html import unescape
from html.parser import HTMLParser
from http.cookiejar import CookieJar
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
database = 'PlasticFactory_ProductionCostUi_' + uuid.uuid4().hex
assert re.fullmatch(r'PlasticFactory_ProductionCostUi_[0-9a-f]{32}', database)
environment = os.environ.copy()
environment['ConnectionStrings__Factory'] = rf'Server=(localdb)\MSSQLLocalDB;Database={database};Trusted_Connection=True;MultipleActiveResultSets=False;TrustServerCertificate=True'
environment['ASPNETCORE_ENVIRONMENT'] = 'Development'
assembly = str(ROOT / 'bin/Debug/net10.0/PlasticFactoryManagement.dll')
server = None
checks = 0
log = tempfile.TemporaryFile()


def check(condition, name):
    global checks
    if not condition:
        raise AssertionError(name)
    checks += 1
    print('PASS HTTP:', name, flush=True)


def sql(query):
    result = subprocess.run(['sqlcmd', '-S', r'(localdb)\MSSQLLocalDB', '-d', database,
                             '-b', '-h', '-1', '-W', '-Q', 'SET NOCOUNT ON; ' + query],
                            capture_output=True, text=True, check=True)
    return result.stdout.strip()


class Form(HTMLParser):
    def __init__(self, text):
        super().__init__()
        self.inputs = {}
        self.feed(text)

    def handle_starttag(self, tag, attrs):
        values = dict(attrs)
        if tag == 'input' and 'name' in values:
            self.inputs[values['name']] = values.get('value', '')


class NoRedirect(urllib.request.HTTPRedirectHandler):
    def redirect_request(self, req, fp, code, msg, headers, newurl):
        return None


def client():
    return urllib.request.build_opener(urllib.request.HTTPCookieProcessor(CookieJar()), NoRedirect())


def request(session, path, fields=None):
    data = None if fields is None else urllib.parse.urlencode(fields).encode()
    req = urllib.request.Request(address + path, data=data)
    try:
        response = session.open(req, timeout=15)
    except urllib.error.HTTPError as failure:
        response = failure
    return response.code, response.headers, unescape(response.read().decode('utf-8'))


def form_fields(session, path):
    status, _, body = request(session, path)
    check(status == 200 and 'dir="rtl"' in body, path + ' renders RTL form')
    inputs = Form(body).inputs
    return {'RequestKey': inputs['RequestKey'], '__RequestVerificationToken': inputs['__RequestVerificationToken']}, body


def opening(session, kg, cost):
    fields, _ = form_fields(session, '/Inventory/Opening')
    fields.update(ItemId=mixed, Stage='Mixed', Quantity=kg, HistoricalCost=cost, Date='2026-10-01')
    status, headers, _ = request(session, '/Inventory/Opening', fields)
    check(status == 302 and '/Inventory/OpeningDetails/' in headers.get('Location', ''), 'opening cost source posted')
    document = int(headers['Location'].rsplit('/', 1)[1])
    return int(sql(f'SELECT Id FROM Batches WHERE DocumentLineId IN (SELECT Id FROM DocumentLine WHERE DocumentId={document})'))


def operation(session, path, fields, expected):
    status, headers, _ = request(session, path, fields)
    check(status == 302 and '/Details/' in headers.get('Location', ''), path + ' posts')
    location = headers['Location']
    document = int(location.rsplit('/', 1)[1])
    status, _, body = request(session, location)
    check(status == 200 and 'تسوية تكلفة العملية التاريخية' in body and expected in body,
          location + ' renders saved six-decimal cost breakdown')
    check(Decimal(sql(f'SELECT SUM(OriginalCost) FROM Batches WHERE DocumentLineId IN (SELECT Id FROM DocumentLine WHERE DocumentId={document})')) == Decimal(expected.replace(',', '')),
          location + ' original output costs match expectation')
    check(Decimal(sql(f'SELECT SUM(Total) FROM DocumentLine WHERE DocumentId={document}')) == Decimal(sql(f'SELECT Total FROM Documents WHERE Id={document}')),
          location + ' cent document totals reconcile')
    return document, location, body


try:
    subprocess.run(['dotnet', assembly, '--seed'], cwd=ROOT, env=environment, stdout=log, stderr=log, check=True)
    with socket.socket() as sock:
        sock.bind(('127.0.0.1', 0))
        port = sock.getsockname()[1]
    address = f'http://127.0.0.1:{port}'
    server = subprocess.Popen(['dotnet', assembly, '--urls', address], cwd=ROOT, env=environment,
                              stdout=log, stderr=log, creationflags=subprocess.CREATE_NO_WINDOW)
    anonymous = client()
    for _ in range(80):
        try:
            request(anonymous, '/Account/Login')
            break
        except urllib.error.URLError:
            time.sleep(.1)
    else:
        raise RuntimeError('Verification server failed to start')
    admin = client()
    _, _, page = request(admin, '/Account/Login')
    status, _, _ = request(admin, '/Account/Login', {
        'Email': 'admin@factory.local', 'Password': 'Factory-Dev!2026',
        '__RequestVerificationToken': Form(page).inputs['__RequestVerificationToken']})
    check(status == 302, 'Admin authenticates')
    mixed = int(sql("SELECT Id FROM Items WHERE Code='MIX'"))
    raw = int(sql("SELECT Id FROM Items WHERE Code='PET'"))
    crushed = int(sql("SELECT Id FROM Items WHERE Code='PET-C'"))
    finished = int(sql("SELECT Id FROM Items WHERE Code='PET-G'"))
    crusher = int(sql("SELECT Id FROM ProductionStage WHERE Name=N'الكسارة'"))
    granulator = int(sql("SELECT Id FROM ProductionStage WHERE Name=N'التحبيب'"))
    a = opening(admin, '1000', '5000')
    b = opening(admin, '1000', '9000')
    sort, page = form_fields(admin, '/Sorting/Create')
    check('نسب المصادر تُحفظ كتقدير' in page and 'لا تُعد إدخال تكلفة مرحلة سابقة' in page,
          'sorting form identifies estimated ancestry and newly added costs')
    sort.update(Date='2026-10-02', **{
        'Inputs[0].BatchId': a, 'Inputs[0].Quantity': '1000',
        'Inputs[1].BatchId': b, 'Inputs[1].Quantity': '1000',
        'Lines[0].ItemId': raw, 'Lines[0].Quantity': '2000'})
    sorted_id, sorted_url, _ = operation(admin, '/Sorting/Create', sort, '14,000.000000')
    sorted_batch = int(sql(f'SELECT Id FROM Batches WHERE DocumentLineId IN (SELECT Id FROM DocumentLine WHERE DocumentId={sorted_id})'))
    crush, page = form_fields(admin, '/Production/Create')
    check('إجمالي التشغيل الجديد فقط' in page and 'لا تُضاف مصاريف المصنع العامة تلقائياً' in page,
          'production form explains incremental cost and overhead boundary')
    crush.update(Date='2026-10-03', ProductionStageId=crusher, CostPerKg='.5', **{
        'Inputs[0].BatchId': sorted_batch, 'Inputs[0].Quantity': '2000',
        'Lines[0].ItemId': crushed, 'Lines[0].Quantity': '2000'})
    crush_id, _, _ = operation(admin, '/Production/Create', crush, '15,000.000000')
    crushed_batch = int(sql(f'SELECT Id FROM Batches WHERE DocumentLineId IN (SELECT Id FROM DocumentLine WHERE DocumentId={crush_id})'))
    gran, _ = form_fields(admin, '/Production/Create')
    gran.update(Date='2026-10-04', ProductionStageId=granulator, OtherDirectCost='1000', **{
        'Inputs[0].BatchId': crushed_batch, 'Inputs[0].Quantity': '2000',
        'Lines[0].ItemId': finished, 'Lines[0].Quantity': '2000'})
    gran_id, gran_url, body = operation(admin, '/Production/Create', gran, '16,000.000000')
    check('15,000.000000' in body and '1,000.000000' in body and '0.000000' in body,
          'granulation shows inherited cost plus only its new cost and zero difference')
    status, headers, _ = request(admin, '/Production/Create', gran)
    check(status == 302 and headers['Location'] == gran_url, 'production retry returns original operation')
    for path in (sorted_url, gran_url):
        status, headers, _ = request(anonymous, path)
        check(status == 302 and '/Account/Login' in headers.get('Location', ''), 'anonymous cannot read costing ' + path)
    _, _, body = request(admin, f'/Inventory/Details/{sorted_batch}')
    check('نسب المصادر تقديرية' in body and 'ليست إثباتاً مادياً للأصل' in body,
          'batch lineage explicitly identified as estimated')
    tiny = opening(admin, '3', '.01')
    split, _ = form_fields(admin, '/Sorting/Create')
    split.update(Date='2026-10-05', **{
        'Inputs[0].BatchId': tiny, 'Inputs[0].Quantity': '3',
        'Lines[0].ItemId': raw, 'Lines[0].Quantity': '1',
        'Lines[1].ItemId': crushed, 'Lines[1].Quantity': '1',
        'Lines[2].ItemId': finished, 'Lines[2].Quantity': '1'})
    split_id, split_url, body = operation(admin, '/Sorting/Create', split, '0.010000')
    check('0.003333' in body and '0.003334' in body, 'fractional allocations render with exact residual')
    # Model an old posting's display mismatch, without changing its inventory costs.
    sql(f'UPDATE DocumentLine SET Total=0 WHERE DocumentId={split_id}')
    status, _, body = request(admin, split_url)
    check(status == 200 and 'فرق تقريب بنود المستند التاريخي' in body,
          'legacy mismatch is shown for review without rewriting it')
    check(Decimal(sql(f'SELECT SUM(Total) FROM DocumentLine WHERE DocumentId={split_id}')) == 0,
          'legacy document line amounts remain untouched after reading')
    print(f'{checks} HTTP checks passed.', flush=True)
finally:
    if server:
        server.terminate()
        try:
            server.wait(timeout=15)
        except subprocess.TimeoutExpired:
            server.kill()
            server.wait()
    cleanup = subprocess.run(['sqlcmd', '-S', r'(localdb)\MSSQLLocalDB', '-d', 'master', '-b', '-Q',
                              f"IF DB_ID(N'{database}') IS NOT NULL BEGIN ALTER DATABASE [{database}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{database}]; END"],
                             capture_output=True, text=True)
    cleanup.check_returncode()
    log.close()
    print('Disposable production-cost HTTP database cleanup: OK', flush=True)
