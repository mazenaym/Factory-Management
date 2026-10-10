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
database = 'PlasticFactory_ProfitabilityUi_' + uuid.uuid4().hex
assert re.fullmatch(r'PlasticFactory_ProfitabilityUi_[0-9a-f]{32}', database)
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
    fields.update(ItemId=finished, Stage='Granulated', Quantity=kg, HistoricalCost=cost, Date='2026-10-01')
    status, headers, _ = request(session, '/Inventory/Opening', fields)
    check(status == 302 and '/Inventory/OpeningDetails/' in headers.get('Location', ''), 'opening cost source posted')
    document = int(headers['Location'].rsplit('/', 1)[1])
    return int(sql(f'SELECT Id FROM Batches WHERE DocumentLineId IN (SELECT Id FROM DocumentLine WHERE DocumentId={document})'))


def login(session, email):
    _, _, page = request(session, '/Account/Login')
    status, _, _ = request(session, '/Account/Login', {
        'Email': email, 'Password': 'Factory-Dev!2026',
        '__RequestVerificationToken': Form(page).inputs['__RequestVerificationToken']})
    check(status == 302, email + ' authenticates')


try:
    subprocess.run(['dotnet', assembly, '--seed'], cwd=ROOT, env=environment, stdout=log, stderr=log, check=True)
    for role in ('Owner', 'Employee'):
        environment.update(UserEmail=f'profit-{role.lower()}@factory.local', UserPassword='Factory-Dev!2026', UserRole=role)
        subprocess.run(['dotnet', assembly, '--create-user'], cwd=ROOT, env=environment, stdout=log, stderr=log, check=True)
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
    login(admin, 'admin@factory.local')
    finished = int(sql("SELECT Id FROM Items WHERE Code='PET-G'"))
    customer = int(sql('SELECT TOP(1) Id FROM Parties WHERE Kind=1 ORDER BY Id'))
    source = opening(admin, '200', '1800')
    fields, _ = form_fields(admin, '/Sales/Create')
    fields.update(Date='2040-11-10', CustomerId=customer, **{
        'Lines[0].ItemId': finished, 'Lines[0].Quantity': '150', 'Lines[0].UnitPrice': '15',
        'Lines[0].Allocations[0].BatchId': source, 'Lines[0].Allocations[0].Quantity': '150'})
    status, headers, _ = request(admin, '/Sales/Create', fields)
    check(status == 302 and '/Sales/Details/' in headers.get('Location', ''), 'report fixture posts real manually allocated sale')
    sale = int(headers['Location'].rsplit('/', 1)[1])
    _, _, body = request(admin, '/Reports')
    check('/Reports/Profitability' in body, 'profitability integrated under existing Reports')
    paths = {}
    for section in ('Material', 'Source', 'Monthly', 'Prices', 'Valuation', 'Expenses'):
        params = {'section': section, 'from': '2026-10-01' if section == 'Valuation' else '2040-11-01', 'to': '2040-11-30'}
        if section != 'Expenses':
            params['batchId'] = source
        path = '/Reports/Profitability?' + urllib.parse.urlencode(params)
        paths[section] = path
        status, _, body = request(admin, path)
        check(status == 200 and 'dir="rtl"' in body and 'إجماليات النتائج المطابقة' in body,
              section + ' renders real Arabic RTL report')
        check('لا يمثل هذا إقفالاً تاريخياً' in body,
              section + ' discloses current-state cancellation date rules')
        if section in ('Material', 'Source', 'Monthly', 'Prices'):
            check(all(value in body for value in ('2,250.000000', '1,350.000000', '900.000000')),
                  section + ' real persisted revenue COGS and gross profit reconcile')
        if section == 'Source':
            check('نتيجة جزئية' in body and 'تقدير محاسبي' in body and '450.000000' in body,
                  'partial source shows estimated attribution and retained inventory value')
        if section == 'Monthly':
            check('نتيجة التشغيل' in body and 'غير متاح' in body and 'مصروف نشط غير مصنف' in body,
                  'monthly result blocked explicitly by unclassified expenses')
        if section == 'Valuation':
            check('منتج تام' in body and '450.000000' in body and 'ليس قيمة المخزون كما كانت' in body,
                  'inventory current value and receipt-cohort date meaning rendered')
    owner = client()
    login(owner, 'profit-owner@factory.local')
    employee = client()
    login(employee, 'profit-employee@factory.local')
    for section, path in paths.items():
        check(request(owner, path)[0] == 200, 'Owner authorized for ' + section)
        status, headers, _ = request(employee, path)
        check(status == 302 and '/Account/Denied' in headers.get('Location', ''), 'Employee denied ' + section)
        status, headers, _ = request(anonymous, path)
        check(status == 302 and '/Account/Login' in headers.get('Location', ''), 'anonymous challenged ' + section)
    for params, expected in [
        ({'section': 'Material', 'from': '2040-11-30', 'to': '2040-11-01'}, 'تاريخ البداية'),
        ({'section': 'Valuation', 'customerId': customer}, 'مرشح العميل لا ينطبق'),
        ({'section': 'Expenses', 'itemId': finished}, 'لم يُعتمد توزيع مصروفات'),
        ({'section': 'Material', 'itemId': 'invalid'}, 'مرشحات غير صحيحة')]:
        status, _, body = request(admin, '/Reports/Profitability?' + urllib.parse.urlencode(params))
        check(status == 200 and expected in body, 'invalid or unsupported filters display useful validation')
    before = sql(f'SELECT RemainingCost FROM Batches WHERE Id={source}')
    request(admin, paths['Source'])
    check(sql(f'SELECT RemainingCost FROM Batches WHERE Id={source}') == before, 'reading profitability never revalues stock')
    _, _, body = request(admin, f'/Sales/Details/{sale}')
    status, _, _ = request(admin, '/Sales/Cancel', {'id': sale, 'reason': 'Profit report verification',
        '__RequestVerificationToken': Form(body).inputs['__RequestVerificationToken']})
    check(status == 302, 'report cancellation fixture reverses sale safely')
    _, _, body = request(admin, paths['Material'])
    check('2,250.000000' not in body and 'حتى لو أُلغي لاحقاً' in body, 'cancelled sale excluded according to displayed date rule')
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
    print('Disposable profitability HTTP database cleanup: OK', flush=True)

