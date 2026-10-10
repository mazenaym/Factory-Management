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
database = 'PlasticFactory_ExpenseClassificationUi_' + uuid.uuid4().hex
assert re.fullmatch(r'PlasticFactory_ExpenseClassificationUi_[0-9a-f]{32}', database)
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


def expense_form(session, treatment='PeriodOperating', amount='50', **extra):
    fields, body = form_fields(session, '/Expenses/Create')
    fields.update(AccountingTreatment=treatment, CategoryId=category, Amount=amount, Date='2026-10-08', Name='Verified classified expense', Notes='Original audit notes')
    fields.update(extra)
    return fields, body


def post_expense(session, fields):
    status, headers, _ = request(session, '/Expenses/Create', fields)
    check(status == 302 and '/Expenses/Details/' in headers.get('Location', ''), 'classified expense posts through MVC')
    return int(headers['Location'].rsplit('/', 1)[1])


try:
    subprocess.run(['dotnet', assembly, '--seed'], cwd=ROOT, env=environment, stdout=log, stderr=log, check=True)
    for role in ('Owner', 'Employee'):
        environment.update(UserEmail=f'expense-{role.lower()}@factory.local', UserPassword='Factory-Dev!2026', UserRole=role)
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
    category = int(sql('SELECT TOP(1) Id FROM ExpenseCategory ORDER BY Id'))
    operation = int(sql('SELECT TOP(1) Id FROM Documents WHERE Kind=3 AND DirectCost>=100 ORDER BY Id'))
    batch = int(sql(f'SELECT TOP(1) Id FROM Batches WHERE DocumentLineId IN (SELECT Id FROM DocumentLine WHERE DocumentId={operation})'))
    before = sql('SELECT (SELECT Id,OriginalCost,RemainingCost,AvailableKg FROM Batches ORDER BY Id FOR JSON PATH)')
    fields, body = expense_form(admin)
    check('المعالجة المحاسبية' in body and all(label in body for label in ('مصروف تشغيل مباشر', 'مصروف تصنيع عام', 'مصروف عام على المصنع')),
          'RTL entry separates category and required accounting treatment')
    check('direct-expense-fields' in body and 'operation.disabled=batch.disabled' in body, 'operation and batch controls are conditional on direct treatment')
    period = post_expense(admin, fields)
    _, _, body = request(admin, f'/Expenses/Details/{period}')
    check('مصروف عام على المصنع' in body and 'لا يزيد المخزون' in body and 'Original audit notes' in body, 'period detail retains classification and original notes')
    direct_fields, _ = expense_form(admin, 'DirectProduction', '100', DocumentId=operation, InventoryBatchId=batch,
                                    Reference='HTTP/COST-1', ConfirmIncludedInOperationCost='true')
    direct = post_expense(admin, direct_fields)
    status, headers, _ = request(admin, '/Expenses/Create', direct_fields)
    check(status == 302 and headers['Location'] == f'/Expenses/Details/{direct}', 'same classified request replays original expense')
    _, _, body = request(admin, f'/Expenses/Details/{direct}')
    check('داخل تكلفة التشغيل بالفعل' in body and 'HTTP/COST-1' in body, 'direct detail shows included-cost evidence without extra capitalization')
    duplicate, _ = expense_form(admin, 'DirectProduction', '100', DocumentId=operation, Reference=' http/cost-1 ', ConfirmIncludedInOperationCost='true')
    status, _, body = request(admin, '/Expenses/Create', duplicate)
    check(status == 200 and 'مرتبط بمصروف سابق' in body, 'duplicate physical-cost reference rejected with useful form error')
    invalid, _ = expense_form(admin, 'DirectProduction', '10', DocumentId=999999, ConfirmIncludedInOperationCost='true', Reference='HTTP/INVALID')
    status, _, body = request(admin, '/Expenses/Create', invalid)
    check(status == 200 and 'عملية فرز أو تصنيع معتمدة' in body, 'unrelated operation rejected server-side')
    missing, _ = expense_form(admin)
    missing.pop('AccountingTreatment')
    status, _, _ = request(admin, '/Expenses/Create', missing)
    check(status == 200 and sql('SELECT COUNT(*) FROM Expense') == '2', 'missing required treatment cannot post expense')
    shared, _ = expense_form(admin, 'SharedProductionOverhead', '80')
    shared_id = post_expense(admin, shared)
    _, _, body = request(admin, f'/Expenses/Details/{shared_id}')
    check('غير موزع' in body and 'سياسة التوزيع غير معتمدة' in body, 'shared overhead visibly remains unallocated')
    check(sql('SELECT (SELECT Id,OriginalCost,RemainingCost,AvailableKg FROM Batches ORDER BY Id FOR JSON PATH)') == before,
          'all classifications leave existing inventory quantities and costs untouched')
    _, _, body = request(admin, '/Expenses')
    check(all(label in body for label in ('مصروف تشغيل مباشر', 'مصروف تصنيع عام', 'مصروف عام على المصنع')), 'expense list shows treatment and allocation status')
    sql(f"INSERT INTO Expense (ExpenseCategoryId,Amount,Date,Description,Method,Reference,Notes,CreatedAt,CreatedBy,UpdatedAt,UpdatedBy) VALUES ({category},25,'2026-10-08',N'Legacy paper expense',0,N'HTTP-OLD',N'Original historical notes',GETUTCDATE(),N'legacy',GETUTCDATE(),N'legacy')")
    legacy = int(sql("SELECT Id FROM Expense WHERE Reference='HTTP-OLD'"))
    original = sql(f'SELECT (SELECT Id,Amount,Date,AccountingTreatment,Notes,UpdatedAt,CONVERT(varchar(16),Version,2) AS Version FROM Expense WHERE Id={legacy} FOR JSON PATH)')
    _, _, body = request(admin, f'/Expenses/Details/{legacy}')
    check('يحتاج مراجعة' in body and 'Original historical notes' in body, 'historical unknown expense stays readable and visibly flagged')
    _, _, body = request(admin, '/Reports/Profitability?section=Monthly&from=2026-10-08&to=2026-10-08')
    check('مصروف نشط غير مصنف' in body and 'غير متاح' in body, 'unresolved classification prevents finalized profitability with warning')
    _, _, body = request(admin, f'/Expenses/Review/{legacy}')
    review = Form(body).inputs
    review.update(AccountingTreatment='PeriodOperating', Reason='Owner reviewed historical paper receipt', Reference='')
    status, headers, _ = request(admin, '/Expenses/Review', review)
    check(status == 302 and headers['Location'] == f'/Expenses/Details/{legacy}', 'explicit historical classification review posts')
    check(sql(f'SELECT (SELECT Id,Amount,Date,AccountingTreatment,Notes,UpdatedAt,CONVERT(varchar(16),Version,2) AS Version FROM Expense WHERE Id={legacy} FOR JSON PATH)') == original,
          'historical review leaves original expense and audit version unchanged')
    _, _, body = request(admin, f'/Expenses/Details/{legacy}')
    check('Owner reviewed historical paper receipt' in body and 'التصنيف الأصلي غير معروف' in body, 'separate review reason and actor evidence displayed')
    _, _, body = request(admin, f'/FinancialCorrections/Reverse?kind=Expense&id={shared_id}')
    reverse = Form(body).inputs
    reverse.update(Date='2026-10-08', Reason='HTTP controlled reversal')
    status, _, _ = request(admin, '/FinancialCorrections/Reverse', reverse)
    check(status == 302 and Decimal(sql(f'SELECT SUM(Amount) FROM FinancialCorrection WHERE ExpenseId={shared_id}')) == -80,
          'controlled reversal records exact negative amount without removing original')
    owner = client(); login(owner, 'expense-owner@factory.local')
    employee = client(); login(employee, 'expense-employee@factory.local')
    for path in ('/Expenses/Create', f'/Expenses/Details/{direct}', f'/Expenses/Review/{legacy}'):
        check(request(owner, path)[0] in (200, 302), 'Owner authorized ' + path)
        status, headers, _ = request(employee, path)
        check(status == 302 and '/Account/Denied' in headers.get('Location', ''), 'Employee denied ' + path)
        status, headers, _ = request(anonymous, path)
        check(status == 302 and '/Account/Login' in headers.get('Location', ''), 'anonymous challenged ' + path)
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
    print('Disposable expense-classification HTTP database cleanup: OK', flush=True)

