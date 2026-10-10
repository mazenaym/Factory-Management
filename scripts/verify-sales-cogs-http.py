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
database = 'PlasticFactory_SalesCogsUi_' + uuid.uuid4().hex
assert re.fullmatch(r'PlasticFactory_SalesCogsUi_[0-9a-f]{32}', database)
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
        environment.update(UserEmail=f'cogs-{role.lower()}@factory.local', UserPassword='Factory-Dev!2026', UserRole=role)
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
    a = opening(admin, '100', '1000')
    b = opening(admin, '100', '1200')
    fields, body = form_fields(admin, '/Sales/Create')
    check('إيراد البيع وتكلفة البضاعة المباعة' not in body and 'UnitCost' not in body,
          'ordinary sales entry keeps internal costing out of the form')
    fields.update(Date='2026-10-15', CustomerId=customer, **{
        'Lines[0].ItemId': finished, 'Lines[0].Quantity': '150', 'Lines[0].UnitPrice': '15'})
    status, headers, _ = request(admin, '/Sales/Create', fields)
    check(status == 302 and '/Sales/Details/' in headers.get('Location', ''), 'FIFO sale posts through MVC')
    details = headers['Location']
    sale = int(details.rsplit('/', 1)[1])
    status, _, body = request(admin, details)
    check(status == 200 and 'dir="rtl"' in body and 'إيراد البيع وتكلفة البضاعة المباعة' in body,
          'sale detail renders Arabic RTL cost summary')
    check(all(value in body for value in ('2,250.00', '1,600.000000', '650.000000', '28.89', '10.000000', '12.000000')),
          'detail shows saved revenue COGS gross profit margin and unit snapshots')
    check(sql(f'SELECT COUNT(*) FROM SaleAllocation WHERE DocumentLineId IN (SELECT Id FROM DocumentLine WHERE DocumentId={sale})') == '2',
          'MVC sale creates two historical allocations')
    check(Decimal(sql(f'SELECT RemainingCost FROM Batches WHERE Id={b}')) == 600,
          'MVC partial sale preserves unsold batch cost')
    status, headers, _ = request(admin, '/Sales/Create', fields)
    check(status == 302 and headers['Location'] == details and Decimal(sql(f'SELECT AvailableKg FROM Batches WHERE Id={b}')) == 50,
          'MVC retry returns original sale without double consumption')
    number = sql(f'SELECT Number FROM Documents WHERE Id={sale}')
    report = f'/Reports?type=Sale&from=2026-10-01&to=2026-10-31&itemId={finished}&q={urllib.parse.quote(number)}'
    status, _, body = request(admin, report)
    check(status == 200 and '1,600.000000' in body and '650.000000' in body and '28.89' in body,
          'sales report renders full-filter COGS summary')
    owner = client()
    login(owner, 'cogs-owner@factory.local')
    employee = client()
    login(employee, 'cogs-employee@factory.local')
    for path in (details, report):
        status, _, body = request(owner, path)
        check(status == 200 and 'إيراد البيع وتكلفة البضاعة المباعة' in body, 'Owner can view financial costs ' + path)
        status, headers, _ = request(employee, path)
        check(status == 302 and '/Account/Denied' in headers.get('Location', ''), 'Employee cannot view financial costs ' + path)
        status, headers, _ = request(anonymous, path)
        check(status == 302 and '/Account/Login' in headers.get('Location', ''), 'anonymous cannot view financial costs ' + path)
    _, _, body = request(admin, details)
    status, _, _ = request(admin, '/Sales/Cancel', {
        'id': sale, 'reason': 'COGS verification reversal',
        '__RequestVerificationToken': Form(body).inputs['__RequestVerificationToken']})
    check(status == 302, 'MVC sale cancellation posts')
    _, _, body = request(admin, details)
    check('الأرقام التالية تحفظ إيراده وتكلفته الأصلية' in body and '1,600.000000' in body,
          'cancelled detail retains original costs with audit notice')
    _, _, body = request(admin, report)
    check('1,600.000000' not in body and 'هذا ليس تقرير إقفال تاريخي' in body,
          'active sales report excludes cancellation and identifies period limitation')
    check(Decimal(sql(f'SELECT SUM(Cost) FROM InventoryMovement WHERE DocumentId={sale}')) == 0
          and Decimal(sql(f'SELECT SUM(RemainingCost) FROM Batches WHERE Id IN ({a},{b})')) == 2200,
          'MVC cancellation restores exact inventory value')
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
    print('Disposable sales-COGS HTTP database cleanup: OK', flush=True)


