"""MVC and browser checks against an isolated disposable database; never posts to the app database."""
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
from html import unescape
from html.parser import HTMLParser
from http.cookiejar import CookieJar
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
database = 'PlasticFactory_PurchaseExpensesUi_' + uuid.uuid4().hex
assert re.fullmatch(r'PlasticFactory_PurchaseExpensesUi_[0-9a-f]{32}', database)
environment = os.environ.copy()
environment.update(ConnectionStrings__Factory=rf'Server=(localdb)\MSSQLLocalDB;Database={database};Trusted_Connection=True;MultipleActiveResultSets=False;TrustServerCertificate=True', ASPNETCORE_ENVIRONMENT='Development')
assembly = str(ROOT / os.environ.get('PURCHASE_EXPENSES_ASSEMBLY', 'bin/PurchaseExpenses/net10.0/PlasticFactoryManagement.dll'))
server = None
checks = 0
log = tempfile.TemporaryFile()

def check(ok, name):
    global checks
    assert ok, name
    checks += 1
    print('PASS HTTP:', name, flush=True)

def sql(query):
    return subprocess.run(['sqlcmd', '-S', r'(localdb)\MSSQLLocalDB', '-d', database, '-b', '-h', '-1', '-W', '-Q', 'SET NOCOUNT ON; ' + query], capture_output=True, text=True, check=True).stdout.strip()

class Inputs(HTMLParser):
    def __init__(self, html):
        super().__init__()
        self.values = {}
        self.feed(html)
    def handle_starttag(self, tag, attrs):
        attrs = dict(attrs)
        if tag == 'input' and 'name' in attrs:
            self.values[attrs['name']] = attrs.get('value', '')

class NoRedirect(urllib.request.HTTPRedirectHandler):
    def redirect_request(self, req, fp, code, msg, headers, newurl):
        return None

def client():
    return urllib.request.build_opener(urllib.request.HTTPCookieProcessor(CookieJar()), NoRedirect())

def request(session, path, fields=None):
    req = urllib.request.Request(address + path, data=None if fields is None else urllib.parse.urlencode(fields).encode())
    try:
        response = session.open(req, timeout=15)
    except urllib.error.HTTPError as error:
        response = error
    return response.code, response.headers, unescape(response.read().decode())

try:
    subprocess.run(['dotnet', assembly, '--seed'], cwd=ROOT, env=environment, stdout=log, stderr=log, check=True)
    with socket.socket() as sock:
        sock.bind(('127.0.0.1', 0))
        port = sock.getsockname()[1]
    address = f'http://127.0.0.1:{port}'
    server = subprocess.Popen(['dotnet', assembly, '--urls', address], cwd=ROOT, env=environment, stdout=log, stderr=log, creationflags=subprocess.CREATE_NO_WINDOW)
    admin = client()
    for _ in range(80):
        try:
            _, _, html = request(admin, '/Account/Login')
            break
        except urllib.error.URLError:
            time.sleep(.1)
    else:
        raise RuntimeError('Verification server did not start')
    token = Inputs(html).values['__RequestVerificationToken']
    status, _, _ = request(admin, '/Account/Login', {'Email': 'admin@factory.local', 'Password': 'Factory-Dev!2026', '__RequestVerificationToken': token})
    check(status == 302, 'finance user authenticates')
    supplier = sql('SELECT TOP(1) Id FROM Parties WHERE Kind=0 ORDER BY Id')
    item = sql('SELECT TOP(1) Id FROM Items ORDER BY Id')
    categories = sql('SELECT TOP(2) Id FROM ExpenseCategory ORDER BY Id').splitlines()
    status, _, html = request(admin, '/Purchases/Create')
    check(status == 200 and 'purchase-expense-template' in html, 'incoming form renders optional expenses')
    inputs = Inputs(html).values
    fields = {'RequestKey': inputs['RequestKey'], '__RequestVerificationToken': inputs['__RequestVerificationToken'],
              'Date': time.strftime('%Y-%m-%d'), 'SupplierId': supplier, 'Paid': '100',
              'Lines[0].ItemId': item, 'Lines[0].Quantity': '100', 'Lines[0].UnitPrice': '10',
              'Expenses[0].CategoryId': categories[0], 'Expenses[0].Description': 'Transport HTTP', 'Expenses[0].Amount': '50.25', 'Expenses[0].Method': 'Cash',
              'Expenses[1].CategoryId': categories[1], 'Expenses[1].Description': 'Labour HTTP', 'Expenses[1].Amount': '20', 'Expenses[1].Method': 'BankTransfer'}
    invalid = dict(fields, **{'Expenses[1].Amount': '20.001'})
    before = sql('SELECT COUNT(*) FROM Documents')
    status, _, html = request(admin, '/Purchases/Create', invalid)
    check(status == 200 and sql('SELECT COUNT(*) FROM Documents') == before, 'invalid expense precision rejects the whole purchase')
    values = Inputs(html).values
    check(values.get('Expenses[0].Description') == 'Transport HTTP' and values.get('Expenses[1].Amount') == '20.001', 'validation redisplays all expense entries at their original precision')
    status, headers, _ = request(admin, '/Purchases/Create', fields)
    check(status == 302 and '/Purchases/Details/' in headers.get('Location', ''), 'purchase and accounting expenses save together')
    receipt = headers['Location']
    receipt_id = receipt.rsplit('/', 1)[1]
    check(sql(f'SELECT COUNT(*) FROM Expense WHERE PurchaseDocumentId={receipt_id}') == '2', 'two separate accounting expenses are persisted')
    check(sql(f'SELECT Total FROM Documents WHERE Id={receipt_id}') == '1000.00', 'invoice total excludes additional expenses')
    status, headers, _ = request(admin, '/Purchases/Create', fields)
    check(status == 302 and headers['Location'] == receipt and sql(f'SELECT COUNT(*) FROM Expense WHERE PurchaseDocumentId={receipt_id}') == '2', 'HTTP replay cannot duplicate expenses')
    for path, text in [(receipt, 'Transport HTTP'), ('/Accounts', 'مصاريف الشهر حسب النوع'), ('/Expenses', 'إجمالي المصروفات حسب النوع'), (f'/Expenses?categoryId={categories[0]}', 'Transport HTTP')]:
        status, _, html = request(admin, path)
        check(status == 200 and text in html, 'renders saved expenses at ' + path)
    expense_id = sql(f'SELECT MIN(Id) FROM Expense WHERE PurchaseDocumentId={receipt_id}')
    status, _, html = request(admin, '/Expenses/Details/' + expense_id)
    check(status == 200 and receipt in html, 'expense details link back to incoming receipt')
    status, _, html = request(admin, f'/Expenses/Create?purchaseDocumentId={receipt_id}')
    check(status == 200 and Inputs(html).values.get('PurchaseDocumentId') == receipt_id, 'additional expense form retains receipt context')
    anonymous = client()
    status, headers, _ = request(anonymous, '/Accounts')
    check(status == 302 and '/Account/Login' in headers.get('Location', ''), 'accounts remain authenticated')
    browser_env = environment.copy()
    browser_env.update(PURCHASE_EXPENSES_BASE=address, PURCHASE_EXPENSES_SUPPLIER=supplier, PURCHASE_EXPENSES_ITEM=item, PURCHASE_EXPENSES_CATEGORIES=','.join(categories))
    subprocess.run(['node', str(ROOT / 'scripts/verify-purchase-expenses-browser.cjs')], cwd=ROOT, env=browser_env, check=True)
    print(f'{checks} purchase expense HTTP checks passed.', flush=True)
except Exception:
    log.seek(0)
    print(log.read().decode(errors='replace')[-6000:])
    raise
finally:
    if server:
        server.terminate()
        try:
            server.wait(timeout=15)
        except subprocess.TimeoutExpired:
            server.kill()
            server.wait()
    subprocess.run(['sqlcmd', '-S', r'(localdb)\MSSQLLocalDB', '-d', 'master', '-b', '-Q', f"IF DB_ID(N'{database}') IS NOT NULL BEGIN ALTER DATABASE [{database}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{database}]; END"], capture_output=True, check=True)
    log.close()
    print('Disposable purchase expense database cleanup: OK', flush=True)
