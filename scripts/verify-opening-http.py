import os, re, uuid, json, socket, subprocess, tempfile, time, urllib.request, urllib.parse, urllib.error, http.cookiejar
from html.parser import HTMLParser
from html import unescape
from decimal import Decimal
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
db_name = 'PlasticFactory_OpeningUi_' + uuid.uuid4().hex
assert re.fullmatch(r'PlasticFactory_OpeningUi_[0-9a-f]{32}', db_name)
env = os.environ.copy()
env['ConnectionStrings__Factory'] = rf'Server=(localdb)\MSSQLLocalDB;Database={db_name};Trusted_Connection=True;MultipleActiveResultSets=False;TrustServerCertificate=True'
env['ASPNETCORE_ENVIRONMENT'] = 'Development'
dll = str(ROOT / 'bin/Debug/net10.0/PlasticFactoryManagement.dll')
checks = 0
proc = None
log = tempfile.TemporaryFile()

def check(ok, label):
    global checks
    assert ok, label
    checks += 1
    print('PASS HTTP:', label, flush=True)

def sql(query):
    p = subprocess.run(['sqlcmd', '-S', r'(localdb)\MSSQLLocalDB', '-d', db_name, '-b', '-h', '-1', '-W', '-Q', 'SET NOCOUNT ON; ' + query], capture_output=True, text=True, check=True)
    return p.stdout.strip()

class Parser(HTMLParser):
    def __init__(self, text):
        super().__init__(); self.inputs = {}; self.options = {}; self.sel = None
        self.feed(text)
    def handle_starttag(self, tag, attrs):
        a = dict(attrs)
        if tag == 'input' and 'name' in a:
            self.inputs[a['name']] = a.get('value', '')
        if tag == 'select': self.sel = a.get('name'); self.options[self.sel] = []
        if tag == 'option' and self.sel and a.get('value'): self.options[self.sel].append(a['value'])
    def handle_endtag(self, tag):
        if tag == 'select': self.sel = None

class NoRedirect(urllib.request.HTTPRedirectHandler):
    def redirect_request(self, req, fp, code, msg, headers, newurl): return None

def client():
    return urllib.request.build_opener(urllib.request.HTTPCookieProcessor(http.cookiejar.CookieJar()), NoRedirect())

def request(c, path, data=None):
    req = urllib.request.Request(base + path, data=None if data is None else urllib.parse.urlencode(data).encode())
    try: response = c.open(req, timeout=15)
    except urllib.error.HTTPError as e: response = e
    return response.code, response.headers, unescape(response.read().decode('utf-8'))

def login(c, email):
    status, _, body = request(c, '/Account/Login')
    form = Parser(body).inputs
    status, headers, _ = request(c, '/Account/Login', {'Email': email, 'Password': 'Factory-Dev!2026', '__RequestVerificationToken': form['__RequestVerificationToken']})
    check(status == 302 and headers['Location'] == '/', 'login ' + email)

def opening_form(c, **overrides):
    status, _, body = request(c, '/Inventory/Opening')
    check(status == 200 and 'dir="rtl"' in body, 'opening form renders Arabic RTL')
    parsed = Parser(body)
    values = {'RequestKey': parsed.inputs['RequestKey'], '__RequestVerificationToken': parsed.inputs['__RequestVerificationToken'], 'ItemId': sql("SELECT Id FROM Items WHERE Code='MIX'"), 'Stage': 'Mixed', 'Quantity': '2000', 'HistoricalCost': '18000', 'Date': '2026-10-01', 'Notes': 'HTTP opening verification'}
    values.update(overrides)
    return values

try:
    subprocess.run(['dotnet', dll, '--seed'], cwd=ROOT, env=env, stdout=log, stderr=log, check=True)
    env.update(UserEmail='opening-employee@factory.local', UserPassword='Factory-Dev!2026', UserRole='Employee')
    subprocess.run(['dotnet', dll, '--create-user'], cwd=ROOT, env=env, stdout=log, stderr=log, check=True)
    env.update(UserEmail='opening-owner@factory.local', UserRole='Owner')
    subprocess.run(['dotnet', dll, '--create-user'], cwd=ROOT, env=env, stdout=log, stderr=log, check=True)
    with socket.socket() as sock:
        sock.bind(('127.0.0.1', 0)); port = sock.getsockname()[1]
    base = f'http://127.0.0.1:{port}'
    proc = subprocess.Popen(['dotnet', dll, '--urls', base], cwd=ROOT, env=env, stdout=log, stderr=log, creationflags=subprocess.CREATE_NO_WINDOW)
    anon = client()
    for _ in range(80):
        try:
            request(anon, '/Account/Login'); break
        except urllib.error.URLError: time.sleep(.1)
    else: raise RuntimeError('server did not start')
    for path in ['/Inventory/Opening', '/Inventory/OpeningDetails/1']:
        status, headers, _ = request(anon, path)
        check(status == 302 and '/Account/Login' in headers.get('Location', ''), 'anonymous challenged ' + path)
    admin = client(); login(admin, 'admin@factory.local')
    before = sql('SELECT COUNT(*) FROM Documents WHERE Kind=0')
    ledger_before = sql('SELECT COUNT(*) FROM LedgerEntry')
    # Discover actual table name rather than infer it from DbSet labels.
    form = opening_form(admin)
    missing = dict(form); missing.pop('HistoricalCost')
    status, _, body = request(admin, '/Inventory/Opening', missing)
    check(status == 200 and 'validation-summary-errors' in body, 'missing historical cost rejected by MVC binding')
    status, _, body = request(admin, '/Inventory/Opening', {**form, 'Stage': 'Crushed'})
    check(status == 200 and 'validation-summary-errors' in body and form['RequestKey'] in body, 'stage mismatch rejected and request key retained')
    status, _, _ = request(admin, '/Inventory/Opening', {k:v for k,v in form.items() if k != '__RequestVerificationToken'})
    check(status == 400, 'opening POST requires antiforgery token')
    status, headers, _ = request(admin, '/Inventory/Opening', form)
    check(status == 302 and headers['Location'].startswith('/Inventory/OpeningDetails/'), 'valid opening posts to dedicated details')
    details_path = headers['Location']; doc_id = int(details_path.rsplit('/', 1)[1])
    status, _, body = request(admin, details_path)
    check(status == 200 and '18,000.00' in body and '9.000000' in body and '2026-10-01' in body and 'رصيد افتتاحي' in body, 'opening detail shows historical value unit cost date and origin')
    batch_id = int(re.search(r'href="/Inventory/Details/(\d+)"', body)[1])
    status, headers, _ = request(admin, '/Inventory/Opening', form)
    check(status == 302 and headers['Location'] == details_path, 'HTTP retry returns same opening document')
    check(sql(f'SELECT COUNT(*) FROM InventoryMovement WHERE DocumentId={doc_id}') == '1', 'HTTP retries create one receipt')
    check(sql('SELECT COUNT(*) FROM Documents WHERE Kind=0') == before and sql('SELECT COUNT(*) FROM LedgerEntry') == ledger_before, 'HTTP opening creates no purchase or supplier ledger')
    status, _, body = request(admin, '/Inventory')
    check(status == 200 and '/Inventory/Opening' in body and 'OBL-' in body, 'inventory has usable entry link and opening batch')
    status, _, body = request(admin, f'/Inventory/Details/{batch_id}')
    check(status == 200 and details_path in body and 'رصيد افتتاحي' in body, 'batch history links opening document and labels origin')
    status, _, body = request(admin, f'/Operations?batchId={batch_id}')
    check(status == 200 and 'رصيد افتتاحي' in body, 'operations shows opening origin')
    status, _, sale_page = request(admin, '/Sales/Create')
    p = Parser(sale_page)
    sale = {'__RequestVerificationToken': p.inputs['__RequestVerificationToken'], 'RequestKey': p.inputs['RequestKey'], 'CustomerId': p.options['CustomerId'][0], 'Date': '2026-11-01', 'Paid': '0', 'PaymentMethod': 'Cash', 'Lines[0].ItemId': form['ItemId'], 'Lines[0].Quantity': '1000', 'Lines[0].UnitPrice': '12', 'Lines[0].Allocations[0].BatchId': str(batch_id), 'Lines[0].Allocations[0].Quantity': '1000'}
    status, headers, body = request(admin, '/Sales/Create', sale)
    check(status == 302 and '/Sales/Details/' in headers.get('Location', ''), 'MVC sale accepts opening batch')
    status, _, body = request(admin, headers['Location'])
    check(status == 200 and 'رصيد افتتاحي' in body and 'OPN-' in body, 'sale renders opening origin without supplier')
    check(sql(f'SELECT RemainingCost FROM Batches WHERE Id={batch_id}') == '9000.000000', 'HTTP sale consumes exact historical cost')
    status, _, body = request(admin, details_path)
    token = Parser(body).inputs['__RequestVerificationToken']
    status, headers, _ = request(admin, '/Inventory/ReverseOpening', {'id': str(doc_id), 'reason': 'Used stock cannot reverse', '__RequestVerificationToken': token})
    status, _, body = request(admin, details_path)
    check(status == 200 and 'alert-danger' in body and sql(f'SELECT COUNT(*) FROM InventoryMovement WHERE DocumentId={doc_id}') == '1', 'MVC reversal of used opening shows error without stock changes')
    unused = opening_form(admin, Quantity='3', HistoricalCost='10')
    status, headers, _ = request(admin, '/Inventory/Opening', unused)
    check(status == 302, 'separate unused opening posts')
    unused_path = headers['Location']; unused_id = int(unused_path.rsplit('/',1)[1])
    _, _, body = request(admin, unused_path)
    token = Parser(body).inputs['__RequestVerificationToken']
    status, _, _ = request(admin, '/Inventory/ReverseOpening', {'id': str(unused_id), 'reason': 'Correct paper entry', '__RequestVerificationToken': token})
    status, _, body = request(admin, unused_path)
    check(status == 200 and 'Correct paper entry' in body and Decimal(sql(f'SELECT SUM(Cost) FROM InventoryMovement WHERE DocumentId={unused_id}')) == 0, 'MVC unused opening reverses with reason and exact cost')
    owner = client(); login(owner, 'opening-owner@factory.local')
    owner_form = opening_form(owner, Quantity='1', HistoricalCost='0')
    status, headers, _ = request(owner, '/Inventory/Opening', owner_form)
    check(status == 302 and '/Inventory/OpeningDetails/' in headers.get('Location', ''), 'Owner can post known zero-cost opening inventory')
    employee = client(); login(employee, 'opening-employee@factory.local')
    status, _, body = request(employee, '/Inventory')
    check(status == 200 and '/Inventory/Opening"' not in body and 'التكلفة المتبقية' not in body, 'Employee inventory hides opening entry and costs')
    _, _, body = request(employee, '/Inventory')
    token = Parser(body).inputs['__RequestVerificationToken']
    for path, data in [('/Inventory/Opening', None), (details_path, None), ('/Inventory/Opening', {**form, '__RequestVerificationToken': token}), ('/Inventory/ReverseOpening', {'id':doc_id, 'reason':'Denied', '__RequestVerificationToken':token})]:
        status, headers, _ = request(employee, path, data)
        check(status == 302 and '/Account/Denied' in headers.get('Location', ''), 'Employee denied opening endpoint ' + path)
    print(f'{checks} HTTP checks passed.', flush=True)
finally:
    if proc:
        proc.terminate()
        try: proc.wait(timeout=15)
        except subprocess.TimeoutExpired: proc.kill(); proc.wait()
    cleanup = subprocess.run(['sqlcmd', '-S', r'(localdb)\MSSQLLocalDB', '-d', 'master', '-b', '-Q', f"IF DB_ID(N'{db_name}') IS NOT NULL BEGIN ALTER DATABASE [{db_name}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{db_name}]; END"], capture_output=True, text=True)
    print('Disposable HTTP database cleanup:', 'OK' if cleanup.returncode == 0 else cleanup.stderr, flush=True)





