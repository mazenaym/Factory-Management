"""Render every routable Razor page and exercise extended forms on a disposable SQL database."""
import os, re, uuid, json, socket, subprocess, tempfile, time
import urllib.request, urllib.parse, urllib.error, http.cookiejar
from html.parser import HTMLParser
from html import unescape
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
db_name = 'PlasticFactory_FigmaTest_' + uuid.uuid4().hex
env = os.environ.copy()
env['ConnectionStrings__Factory'] = rf'Server=(localdb)\MSSQLLocalDB;Database={db_name};Trusted_Connection=True;TrustServerCertificate=True'
env['ASPNETCORE_ENVIRONMENT'] = 'Development'
dll = str(ROOT / 'bin/Debug/net10.0/PlasticFactoryManagement.dll')
log = tempfile.TemporaryFile()
proc = None
checks = 0
rendered = []

class Parser(HTMLParser):
    def __init__(self, text):
        super().__init__(); self.fields = {}; self.forms = []; self.current = None; self.links = []; self.feed(text)
    def handle_starttag(self, tag, attrs):
        a = dict(attrs)
        if tag == 'form': self.current = {'attrs': a, 'inputs': {}}; self.forms.append(self.current)
        if tag == 'input' and 'name' in a:
            self.fields[a['name']] = a.get('value', '')
            if self.current is not None: self.current['inputs'][a['name']] = a.get('value', '')
        if tag == 'a' and a.get('href', '').startswith('/'): self.links.append(a['href'])
    def handle_endtag(self, tag):
        if tag == 'form': self.current = None

class NoRedirect(urllib.request.HTTPRedirectHandler):
    def redirect_request(self, req, fp, code, msg, headers, newurl): return None

client = urllib.request.build_opener(urllib.request.HTTPCookieProcessor(http.cookiejar.CookieJar()), NoRedirect())
def request(path, data=None):
    req = urllib.request.Request(base + path, data=None if data is None else urllib.parse.urlencode(data).encode())
    try: response = client.open(req, timeout=30)
    except urllib.error.HTTPError as e: response = e
    return response.code, response.headers, unescape(response.read().decode('utf-8'))
def check(ok, label):
    global checks
    assert ok, label
    checks += 1; print('PASS:', label, flush=True)
def sql(query):
    result = subprocess.run(['sqlcmd', '-S', r'(localdb)\MSSQLLocalDB', '-d', db_name, '-b', '-h', '-1', '-W', '-Q', 'SET NOCOUNT ON; '+query],capture_output=True,text=True,check=True)
    return result.stdout.strip()
def post(path, values, expected=302):
    status, _, body = request(path)
    assert status == 200, path
    fields = Parser(body).fields
    values = {**{k:v for k,v in fields.items() if k in ('RequestKey', '__RequestVerificationToken', 'Version', 'OriginalRowVersion')}, **values}
    status, headers, body = request(path, values)
    check(status == expected, 'POST '+path+' -> '+str(expected))
    if expected == 200: check('validation-summary-errors' in body, 'Arabic validation redisplayed '+path)
    return headers, body
def render(path):
    status, _, body = request(path)
    if status == 302: return None
    check(status == 200, 'GET '+path)
    check('dir="rtl"' in body and '/css/figma.css' in body, 'RTL design layout '+path)
    for form in Parser(body).forms:
        if form['attrs'].get('method', '').lower() == 'post':
            check('__RequestVerificationToken' in form['inputs'], 'antiforgery '+path)
    rendered.append(path)
    return Parser(body)

try:
    subprocess.run(['dotnet', dll, '--seed'],cwd=ROOT,env=env,stdout=log,stderr=log,check=True,creationflags=subprocess.CREATE_NO_WINDOW)
    with socket.socket() as sock: sock.bind(('127.0.0.1',0)); port=sock.getsockname()[1]
    base=f'http://127.0.0.1:{port}'
    proc=subprocess.Popen(['dotnet',dll,'--urls',base],cwd=ROOT,env=env,stdout=log,stderr=log,creationflags=subprocess.CREATE_NO_WINDOW)
    for _ in range(100):
        try: request('/Account/Login'); break
        except urllib.error.URLError: time.sleep(.1)
    token=Parser(request('/Account/Login')[2]).fields['__RequestVerificationToken']
    status,_,_=request('/Account/Login',{'Email':'admin@factory.local','Password':'Factory-Dev!2026','__RequestVerificationToken':token})
    check(status==302,'fixture sign-in')
    # Real form submissions supply the missing page fixtures; these never touch the configured factory database.
    post('/Associations/Create',{'Date':'2026-10-01','Name':'UI test association','Amount':'100','Months':'3','PayoutTurn':'2','PaymentDay':'10'})
    post('/WorkerAdvances/Create',{'Date':'2026-10-08','WorkerId':'1','Amount':'50','Notes':'UI test'})
    post('/Cheques/Create',{'Date':'2026-10-08','PartyId':'1','Amount':'100','Reference':'UI-CHEQUE','Bank':'Test bank','DueDate':'2026-10-09'})
    post('/Expenses/Create',{'Date':'2026-10-08','CategoryId':'1','Name':'UI test expense','Amount':'25','Method':'Cash','AccountingTreatment':'PeriodOperating'})
    post('/Attendance/Create',{'Date':'2026-10-05','WorkerId':'1','AttendanceStatus':'Present','DayFraction':'1','OvertimeHours':'0'})
    for day in ['06','07','08','09','10']:
        post('/Attendance/Create',{'Date':'2026-10-'+day,'WorkerId':'1','AttendanceStatus':'Present','DayFraction':'1','OvertimeHours':'0'})
    payroll,_=post('/Payroll/Create',{'Date':'2026-10-05','WorkingDays':'6'})
    post('/Inventory/Opening',{'ItemId':'1','Stage':'Mixed','Quantity':'10','HistoricalCost':'100','Date':'2026-10-01','Notes':'UI fixture'})
    # Exercise failed binding/validation without changing business records.
    for path, values in [('/Customers/Edit',{'Name':''}),('/Suppliers/Edit',{'Name':''}),('/Items/Edit',{'Name':''}),('/Workers/Edit',{'Name':''}),('/ProductionStages/Edit',{'Name':''}),('/ExpenseCategories/Edit',{'Name':''}),('/Associations/Create',{'Name':''}),('/Payroll/Create',{'WorkingDays':'0'}),('/Cheques/Create',{'Amount':'-1'})]:
        post(path,values,200)
    routes=['/','/Account/Login','/Home/Error','/Accounts?tab=suppliers','/Attendance/Day','/Associations/Trash','/Inventory/Opening','/Payments/Pay','/Reports/Profitability']
    for p in sorted((ROOT/'Views').glob('*/*.cshtml')):
        if p.parent.name in ('Shared','Home','Account') or p.name.startswith('_'): continue
        if p.stem in ('Index','Create','Edit'):
            if p.parent.name in ('Associations','Attendance') and p.stem=='Edit': continue
            routes.append('/'+p.parent.name+('/'+p.stem if p.stem!='Index' else ''))
    routes += ['/Purchases/Details/1','/Sorting/Details/2','/Production/Details/3','/Production/Details/4','/Sales/Details/5','/Inventory/Details/2','/Workers/Details/1','/Customers/Details/2','/Suppliers/Details/1','/Associations/Edit/1','/Associations/EditInstallment/1','/Associations/Delete/1','/Associations/DeleteInstallment/1','/Attendance/Edit/1','/Expenses/Details/1','/FinancialCorrections/Reverse?kind=Expense&id=1',payroll['Location']]
    visited=set()
    for path in routes:
        if path in visited: continue
        visited.add(path); parsed=render(path)
        if parsed:
            # Discover actual record ids and report section/type links from rendered views.
            for link in parsed.links:
                if (re.match(r'^/(Inventory/OpeningDetails|Operations\?batchId|Reports\?|Reports/Profitability\?)',link) and link not in visited):
                    visited.add(link); render(link)
    # A legacy expense is a read-only UI fixture for the historical review form.
    expense_table = sql("SELECT t.name FROM sys.tables t JOIN sys.columns c ON c.object_id=t.object_id WHERE c.name='AccountingTreatment' AND t.name NOT LIKE '%Review%'")
    assert re.fullmatch(r'[A-Za-z][A-Za-z0-9_]*', expense_table)
    sql(f'UPDATE [{expense_table}] SET AccountingTreatment=NULL, AllocationStatus=NULL, InventoryBatchId=NULL WHERE Id=1')
    render('/Expenses/Review/1')
    # Check delivered local fonts and CSS rather than relying on an external font service.
    for asset in ['/css/figma.css','/css/cairo.css','/js/figma.js']:
        check(request(asset)[0]==200,'local asset '+asset)
    (ROOT/'.artifacts/figma-http-pages.json').write_text(json.dumps({'checks':checks,'routes':rendered},ensure_ascii=False,indent=2),encoding='utf-8')
    print(f'{checks} checks passed; {len(rendered)} page/state renders.',flush=True)
finally:
    if proc: proc.terminate(); proc.wait(timeout=20)
    assert re.fullmatch(r'PlasticFactory_FigmaTest_[0-9a-f]{32}',db_name)
    subprocess.run(['sqlcmd','-S',r'(localdb)\MSSQLLocalDB','-d','master','-b','-Q',f"IF DB_ID('{db_name}') IS NOT NULL BEGIN ALTER DATABASE [{db_name}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{db_name}]; END"],capture_output=True)
    log.close()
