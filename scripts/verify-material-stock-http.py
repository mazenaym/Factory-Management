"""Real MVC material quantity checks on a disposable LocalDB database; run after dotnet build."""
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
database = 'PlasticFactory_MaterialStockUi_' + uuid.uuid4().hex
assert re.fullmatch(r'PlasticFactory_MaterialStockUi_[0-9a-f]{32}', database)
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


def login(session, email):
    _, _, page = request(session, '/Account/Login')
    status, _, _ = request(session, '/Account/Login', {
        'Email': email, 'Password': 'Factory-Dev!2026',
        '__RequestVerificationToken': Form(page).inputs['__RequestVerificationToken']})
    check(status == 302, email + ' authenticates')


def fields(session, path):
    status, _, page = request(session, path)
    check(status == 200, path + ' renders')
    return Form(page).inputs, page

def post_document(path, values):
    form, _ = form_fields(admin, path)
    form.update(values)
    status, headers, body = request(admin, path, form)
    check(status == 302 and '/Details/' in headers.get('Location',''), path + ' posts material quantities')
    return int(headers['Location'].rsplit('/',1)[1]), body

def stock(item):
    return Decimal(sql(f'SELECT COALESCE(SUM(AvailableKg),0) FROM Batches WHERE ItemId={item}'))

try:
    subprocess.run(['dotnet', assembly, '--seed'], cwd=ROOT, env=environment, stdout=log, stderr=log, check=True)
    for role in ('Owner', 'Employee'):
        environment.update(UserEmail=f'material-{role.lower()}@factory.local', UserPassword='Factory-Dev!2026', UserRole=role)
        subprocess.run(['dotnet', assembly, '--create-user'], cwd=ROOT, env=environment, stdout=log, stderr=log, check=True)
    with socket.socket() as sock:
        sock.bind(('127.0.0.1', 0)); port = sock.getsockname()[1]
    address = f'http://127.0.0.1:{port}'
    server = subprocess.Popen(['dotnet', assembly, '--urls', address], cwd=ROOT, env=environment,
                              stdout=log, stderr=log, creationflags=subprocess.CREATE_NO_WINDOW)
    anonymous = client()
    for _ in range(80):
        try:
            request(anonymous, '/Account/Login'); break
        except urllib.error.URLError: time.sleep(.1)
    else: raise RuntimeError('Verification server failed to start')
    admin = client(); login(admin, 'admin@factory.local')
    owner = client(); login(owner, 'material-owner@factory.local')
    employee = client(); login(employee, 'material-employee@factory.local')
    ids = {}
    for code, stage in [('RAW','Mixed'),('SORT','SortedRaw'),('CRUSH','Crushed'),('FIN','Granulated')]:
        form, _ = fields(admin, '/Items/Edit')
        status, _, _ = request(admin, '/Items/Edit', {'__RequestVerificationToken':form['__RequestVerificationToken'],
            'Id':'0','Code':'HTTP-MS-'+code,'Name':'HTTP Material '+code,'Stage':stage,'IsActive':'true'})
        check(status == 302, 'create material '+code)
        ids[code] = int(sql(f"SELECT Id FROM Items WHERE Code='HTTP-MS-{code}'"))
    raw, sorted_item, crushed, finished = (ids[k] for k in ['RAW','SORT','CRUSH','FIN'])
    customer = int(sql('SELECT TOP(1) Id FROM Parties WHERE Kind=1 ORDER BY Id'))
    supplier = int(sql('SELECT TOP(1) Id FROM Parties WHERE Kind=0 ORDER BY Id'))
    crusher = int(sql('SELECT TOP(1) Id FROM ProductionStage ORDER BY Id'))
    granulator = int(sql('SELECT TOP(1) Id FROM ProductionStage ORDER BY Id DESC'))
    receipts = []
    for kg, price, day in [('500','10','01'),('300','20','02')]:
        document, _ = post_document('/Purchases/Create', {'Date':f'2040-10-{day}','SupplierId':supplier,'Paid':'0',
            'Lines[0].ItemId':raw,'Lines[0].Quantity':kg,'Lines[0].UnitPrice':price})
        receipts.append(document)
    check(stock(raw) == 800, 'two incoming orders supply an 800 KG material balance')
    status, _, inventory = request(admin, '/Inventory?q=HTTP-MS-RAW')
    check(status == 200 and inventory.count(f'/Inventory/Material/{raw}') == 1 and '800' in inventory,
          'inventory shows one material row across receipts')
    status, _, available = request(admin, '/Inventory/Availability?date=2040-10-01')
    import json
    data = json.loads(available)
    check(status == 200 and next(x['quantity'] for x in data if x['itemId']==raw) == 500,
          'availability respects receipt date')
    check(all(set(x)=={'itemId','quantity'} for x in data), 'availability response exposes no cost fields')
    for invalid_date in ['','bad','0001-01-01']:
        status, _, _ = request(admin, '/Inventory/Availability?date='+invalid_date)
        check(status == 400, 'invalid availability date rejected '+invalid_date)
    for path in ['/Sorting/Create','/Production/Create','/Sales/Create']:
        _, body = fields(admin, path)
        check('class="form-select material-select"' in body and not re.search(r'name="(?:Inputs|Lines)\[\d+\].*(?:BatchId|Allocations)',body),
              path+' chooses material and never posts a source selector')
    _, _, selected = request(admin, f'/Sorting/Create?itemId={raw}')
    check(f'name="Inputs[0].ItemId"' in selected, 'sorting opens selected material')
    sorting_id, _ = post_document('/Sorting/Create', {'Date':'2040-10-03','Inputs[0].ItemId':raw,'Inputs[0].Quantity':'650',
        'Lines[0].ItemId':sorted_item,'Lines[0].Quantity':'650','WasteKg':'0','CostPerKg':'0','OtherDirectCost':'0'})
    check(stock(raw)==150 and stock(sorted_item)==650, 'sorting crosses both incoming orders without choosing either')
    check(sql(f'SELECT COUNT(*) FROM OperationInput WHERE DocumentId={sorting_id}')=='2', 'actual automatic input evidence is saved')
    status, _, body = request(admin, f'/Sorting/Details/{sorting_id}')
    check(status==200 and 'HTTP Material RAW' in body and 'HTTP Material SORT' in body and 'تسوية تكلفة العملية التاريخية' in body,
          'sorting details render material cost reconciliation')
    counts = sql('SELECT COUNT(*) FROM Documents')
    form, _ = form_fields(admin, '/Sorting/Create')
    form.update({'Date':'2040-10-03','Inputs[0].ItemId':raw,'Inputs[0].Quantity':'151','Lines[0].ItemId':sorted_item,'Lines[0].Quantity':'151'})
    status, _, body = request(admin, '/Sorting/Create', form)
    check(status==200 and 'validation-summary-errors' in body and sql('SELECT COUNT(*) FROM Documents')==counts,
          'insufficient material redisplays input and rolls back')
    form, _ = form_fields(admin, '/Sorting/Create')
    form.update({'Date':'2040-10-03','Inputs[0].BatchId':'1','Inputs[0].Quantity':'1','Lines[0].ItemId':sorted_item,'Lines[0].Quantity':'1'})
    status, _, _ = request(admin, '/Sorting/Create', form)
    check(status==200 and sql('SELECT COUNT(*) FROM Documents')==counts, 'legacy or tampered source-only form cannot bypass material selection')
    production_ids=[]
    for kg in ['200','300']:
        document, _ = post_document('/Production/Create', {'Date':'2040-10-04','ProductionStageId':crusher,
            'Inputs[0].ItemId':sorted_item,'Inputs[0].Quantity':kg,'Lines[0].ItemId':crushed,'Lines[0].Quantity':kg,'CostPerKg':'1'})
        production_ids.append(document)
    granulate, _ = post_document('/Production/Create', {'Date':'2040-10-05','ProductionStageId':granulator,
        'Inputs[0].ItemId':crushed,'Inputs[0].Quantity':'450','Lines[0].ItemId':finished,'Lines[0].Quantity':'450','CostPerKg':'2'})
    check(stock(sorted_item)==150 and stock(crushed)==50 and stock(finished)==450, 'complete multi-stage material flow balances')
    sale, _ = post_document('/Sales/Create', {'Date':'2040-10-06','CustomerId':customer,'Lines[0].ItemId':finished,
        'Lines[0].Quantity':'100','Lines[0].UnitPrice':'30','Paid':'0',
        'Lines[0].Allocations[0].BatchId':'2147483647','Lines[0].Allocations[0].Quantity':'100'})
    check(stock(finished)==350, 'sale consumes selected material and ignores injected manual allocation')
    _, _, body = request(admin, f'/Sales/Details/{sale}')
    token = Form(body).inputs['__RequestVerificationToken']
    status, _, _ = request(admin, '/Sales/Cancel', {'id':sale,'reason':'HTTP return','__RequestVerificationToken':token})
    check(status==302 and stock(finished)==450, 'sale cancellation restores full material balance')
    status, _, body = request(admin, f'/Inventory/Material/{finished}')
    check(status==200 and 'حركة المادة' in body and 'عكس' in body, 'material history renders sale and its reversal')
    source = int(sql(f'SELECT Id FROM Batches WHERE DocumentLineId IN (SELECT Id FROM DocumentLine WHERE DocumentId={receipts[0]})'))
    _, _, body = request(admin, f'/Operations?batchId={source}')
    check(f'/Sorting/Create?itemId={raw}' in body and '/Sorting/Create?batchId=' not in body,
          'old source bookmark resolves to current material workbench')
    for role_client, role in [(owner,'Owner'),(admin,'Admin')]:
        for path in ['/', '/Inventory', f'/Inventory/Material/{raw}', f'/Operations?itemId={raw}',
            f'/Production/Details/{granulate}', f'/Purchases/Details/{receipts[0]}', '/Expenses/Create',
            '/Reports?type=Inventory','/Reports?type=Sale','/Reports/Profitability?section=Material',
            '/Reports/Profitability?section=Source','/Reports/Profitability?section=Valuation',
            '/Accounts','/Payroll','/Workers']:
            status, _, body = request(role_client, path)
            check(status==200, role+' renders '+path)
        _, _, body = request(role_client, '/Expenses/Create')
        check('name="InventoryBatchId"' not in body and 'name="DocumentId"' in body, 'expenses document operation without a source selection')
    for path in ['/Inventory', f'/Inventory/Material/{raw}']:
        status, _, body = request(employee, path)
        check(status==200 and 'قيمة المخزون' not in body and 'متوسط التكلفة' not in body, 'employee quantity view hides financial values '+path)
    for path in ['/Operations','/Sorting/Create','/Production/Create','/Sales/Create','/Inventory/Availability?date=2040-10-01']:
        status, headers, _ = request(employee, path)
        check(status==302 and '/Account/Denied' in headers.get('Location',''), 'employee cannot operate stock '+path)
    for path in ['/Inventory',f'/Inventory/Material/{raw}','/Inventory/Availability?date=2040-10-01']:
        status, headers, _ = request(anonymous, path)
        check(status==302 and '/Account/Login' in headers.get('Location',''), 'anonymous challenged '+path)
    check(sql('SELECT COUNT(*) FROM Batches b WHERE b.AvailableKg<>(SELECT SUM(m.Quantity) FROM InventoryMovement m WHERE m.BatchId=b.Id) OR b.RemainingCost<>(SELECT SUM(m.Cost) FROM InventoryMovement m WHERE m.BatchId=b.Id)')=='0',
          'all actual HTTP postings reconcile to immutable quantity and cost movements')
    # Optional real browser checks against this same disposable server.
    if os.environ.get('MATERIAL_STOCK_BROWSER')=='1':
        browser_env=os.environ.copy()
        browser_env.update(MATERIAL_STOCK_BASE=address, MATERIAL_STOCK_RAW=str(raw), MATERIAL_STOCK_FINISHED=str(finished))
        subprocess.run(['node',str(ROOT/'scripts/verify-material-stock-browser.cjs')],cwd=ROOT,env=browser_env,check=True)
    print(f'{checks} material stock HTTP checks passed.', flush=True)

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
    print('Disposable material-stock HTTP database cleanup: OK', flush=True)


