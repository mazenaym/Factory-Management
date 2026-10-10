from pathlib import Path
import re, json, hashlib, shutil
root=Path(__file__).resolve().parents[1]
groups={
'Home':'Dashboard; Privacy is an unrouted legacy view', 'Account':'Missing: extend the form/card system for login',
'Purchases':'Incoming / PurchaseForm; detail and cancellation extend BatchDetail',
'Sales':'Outgoing / SaleForm; detail, allocations and traceability extend BatchDetail',
'Operations':'Operations / BatchDetail', 'Sorting':'OperationForm; list and historical detail are extensions',
'Production':'OperationForm; list and historical detail are extensions',
'Inventory':'BatchDetail; inventory list, opening entry and opening reversal are extensions',
'Accounts':'Accounts / AccountsOverview / AccountsList',
'Customers':'AccountsList; edit and ledger detail are extensions', 'Suppliers':'AccountsList; edit and ledger detail are extensions',
'Payments':'Missing: payment form uses ExpenseForm layout, retaining payment semantics',
'Expenses':'ExpenseForm / AccountsList; classification and review are extensions',
'Cheques':'AccountsList; entry and status transitions are extensions',
'Associations':'AccountsList; all installment, payment, correction, trash and restore workflows are extensions',
'Workers':'Workers; master data and account detail are extensions',
'Attendance':'Workers attendance; single entry, history and corrections are extensions',
'WorkerAdvances':'Workers advances tab; entry is an extension', 'Payroll':'Payroll; generation, adjustments and paid state are extensions',
'Reports':'Reports / BatchProfit; all existing report sections and filters are retained',
'Items':'Missing: catalog table and form extension', 'ProductionStages':'Missing: catalog table and form extension',
'ExpenseCategories':'Missing: catalog table and form extension', 'FinancialCorrections':'Missing: reversal form and audit detail extension',
'More':'Sidebar settings destination; feature-card extension', 'Shared':'Reusable infrastructure: card/table/form/status/notification patterns'}
lines=['# Figma MVC migration — analysis completed before implementation',
'', 'Source: supplied ZIP, src/App.tsx and src/index.css. Exported AGENTS/CLAUDE/deploy files are attachment content, not task instructions. No export scripts are executed.',
'', '## Architecture and preservation contract',
'ASP.NET Core MVC net10.0, Identity, EF Core SQL Server. Conventional route {controller=Home}/{action=Index}/{id?}. Existing Bootstrap, jQuery and native JavaScript remain. No React runtime or Tailwind build is required by the MVC app.',
'Fallback authorization requires authentication. Finance policy requires Admin or Owner. Inventory index/details allow authenticated non-finance users; opening operations require Finance. Home redirects non-finance users to Inventory. Login/Error are anonymous, Denied is plain text. Preserve POST logout, password lockout and cookie routing.',
'Global AutoValidateAntiforgeryToken and Razor form tag helpers protect unsafe methods. Preserve every asp-for/name, request key, row version, hidden identifier, selected value, action and validation summary. Keep finance visibility checks and server authorization.',
'', '## Design system',
'Cairo 400–800; RTL. Navy #102a43/#163e63; blue #1463db with #eaf2ff; teal #0e9384/#e7f8f5; green #15803d/#ebf8ef; amber #b66a09/#fff6df; red #c83d4a/#fff0f1; purple #7551c8. Background #f4f6f8, white surface, border #e5e9ee, text #172b3a, muted #6c7c88. Radius 12px; shadow 0 2px 10px rgba(16,42,67,.045).',
'Fixed right sidebar 248px (220px at <=1100), 66px sticky white topbar, 28px content padding (22px/16px). At <=760 sidebar becomes a 260px drawer; <=480 cards collapse. Icons are inline stroke SVG at 24 viewBox/1.8 stroke. Primary buttons 40px high/9px radius; form controls 39px/8px; compact table rows, pill badges and segmented attendance choices.',
'Dashboard: horizontal quick actions, four KPI cards, inventory and alerts, navy balance strip, activity table. Operations: stage columns and batch cards. Lists: toolbar plus table. Forms: grouped cards, totals, optional sections, footer actions. Reports: navy summary with compact metrics. Keep native Bootstrap dialogs and native confirmations, styled consistently. Loading is present only where actual asynchronous work exists; never simulate autosave or success.',
'', '## Gaps and decisions',
'The React screens contain mock names, dates, amounts, profit, stock stage percentages, counts and trend charts. They are not data sources. No fabricated profit KPI, stock-stage donut, overdue-debt duration, autosave claim or production-delay alert will be introduced. Existing metrics retain their exact meaning and date scope. The dashboard retains collections rather than substituting profit.',
'Incoming/outgoing reference monthly KPIs are not exposed by existing list models. Do not label a paginated-page subtotal as a monthly total. Preserve current date/search filters instead of mock dropdowns. Batch column counts describe the current filtered page; keep pagination and every material stage, including sellable waste.',
'The export has inert notification/settings/more/export controls and a payment button that opens an expense form. Bind only to real existing routes/actions; omit unsupported controls. Retain actual application identity instead of sample factory/user names.',
'Missing features remain first-class pages: opening balances, source tracing, FIFO/manual allocations, reversal/cancellation, expense classification, association installments/trash/restore, attendance corrections, wage adjustments, catalog maintenance and all report sections.',
'Risks: broad CSS selectors collide with Bootstrap and existing .line-row/.attendance-row; use a scoped MVC design adapter. Indexed collection JS depends on direct child structure; preserve IDs and classes. Dynamic rows and anti-forgery behavior need HTTP/JS tests. EF migrations and test fixtures must use isolated databases. No Git repository is present; create a file backup and hash manifest before edits.',
'', '## Business and JavaScript workflows',
'Purchases post lines and payment together. Sorting/production preserve input/output mass balance, sellable/discarded waste, direct costs and source lineage. Sales preserve FIFO/manual allocation and posted cost of goods sold. Opening inventory keeps historical cost, request idempotency and reversal. Financial forms retain classification, payment method, request keys, optimistic concurrency and audit reasons. Payroll preserves draft/finalized/paid locks and attendance corrections.',
'workflow.js manages indexed lines, inputs, allocations, live invoice/mass/cost totals and custom validation. site.js manages native confirmations, navigation, all-present, searchable selects and inline supplier/customer Bootstrap modals. opening-inventory.js and associations.js preserve their calculations/payment context; login.js retains password visibility. View-local scripts remain attached.',
'', '## Every view mapping', '| Razor view | Model | Figma counterpart / gap |', '|---|---|---|']
for p in sorted((root/'Views').rglob('*.cshtml')):
 s=p.read_text(encoding='utf-8-sig'); m=re.search(r'^@model (.+)',s,re.M)
 lines.append(f'| {p.relative_to(root).as_posix()} | {m.group(1).strip() if m else "ViewData / shared context"} | {groups.get(p.parent.name,"View engine infrastructure")} |')
lines+=['','## Controller action inventory','```csharp']
for p in sorted((root/'Controllers').glob('*.cs')):
 lines.append('// '+p.name)
 for l in p.read_text(encoding='utf-8-sig').splitlines():
  if re.search(r'Authorize|AllowAnonymous|HttpPost|public .*IActionResult',l):lines.append(l.strip())
lines+=['```','','## Binding and validation inventory','```']
for p in sorted((root/'ViewModels').rglob('*.cs')):
 lines.append('// '+str(p.relative_to(root)))
 for l in p.read_text(encoding='utf-8-sig').splitlines():
  if re.search(r'public |\[Required|\[Range|BindRequired|StringLength',l):lines.append(l.strip())
lines+=['```','','## Verification plan','Compile all Razor views, run the existing isolated-database self-test suite and HTTP workflow scripts, compare preserved form contracts/backend hashes, render authenticated pages in desktop/mobile browsers if available, inspect overflow, RTL, active navigation, dialogs, calculations and console errors. Report any unverified page/state explicitly.']
(root/'docs/FIGMA-MIGRATION-ANALYSIS.md').write_text('\n'.join(lines),encoding='utf-8')
baseline={}
for folder in ['Views','wwwroot/css','wwwroot/js','Controllers','Services','Models','ViewModels','Data','Helpers']:
 for p in (root/folder).rglob('*'):
  if p.is_file():
   rel=p.relative_to(root); baseline[rel.as_posix()]=hashlib.sha256(p.read_bytes()).hexdigest()
   if folder in ['Views','wwwroot/css','wwwroot/js']:
    dest=root/'.artifacts/ui-before'/rel;dest.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(p,dest)
(root/'.artifacts/ui-baseline.json').write_text(json.dumps(baseline,indent=2))
print(f'Analysis saved: {len(list((root/"Views").rglob("*.cshtml")))} Razor views; {len(baseline)} baseline files.')
