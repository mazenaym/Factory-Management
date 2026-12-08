# Application-wide redesign delivery

2026-10-10 · `codex/redesign-full-application` · Original functional baseline `dcfc453`.

The attached master request superseded Task 01’s stop before Dashboard and authorized the full application. Presentation coverage now includes all 64 audited endpoints and 20 report modes; all 13 cross-cutting rows are accounted for. X13 remains inactive and unchanged. This is implementation plus safe fixture verification, not certification of financial/stock transactions.

## Safety checkpoint

Repository root: `E:/Projects/inventory`. Git and .NET 10 available. The existing Task 01 changes and user-owned exports were related to this redesign and preserved. A dedicated `codex/redesign-full-application` branch was created from the current Git baseline without resetting, cleaning, overwriting or stashing them. No commit, push or PR was created.

The default build initially failed because the already-running application (PID 29740) locked its executable. It was left running. Baseline and subsequent builds passed with isolated output and `UseAppHost=false`:

```powershell
dotnet build PlasticFactoryManagement.csproj --no-restore -p:UseAppHost=false -o "$env:TEMP\inventory-redesign-build"
```

No application Program.cs startup, EF registration, migration, seed, reset, database connection or transaction write was used by our fixture host. `scripts/test.ps1` invokes a database-writing `--self-test` and was intentionally not run. The running user's application must be restarted through its normal development workflow to load newly compiled Razor views; our fixture host is separate.

## Presentation delivered

| Phase | Implemented composition | Evidence |
|---|---|---|
| 1 | Approved olive rail/header/drawer; local Cairo; accessible focus; credential/recovery and notification presentation | Role/keyboard fixtures; login reveal; source contracts |
| 2 | Dashboard action dock, period register, current stock/follow-up, balances/activity; master fields grouped with distinct create/edit titles; dense lists and useful empty states | Desktop/mobile captures and create/edit fixtures |
| 3 | Stage register and compact batch cards, selected/consumed paths; current versus historical batch evidence; trace section navigation | Selected/consumed and Employee cost/action fixtures |
| 4 | Numbered invoice context, indexed line register, settlement review; separate supplier/customer dialogs; opening historical cost register | Raw FormData, add/remove/reindex, nested allocations, mocked inline JSON and focus |
| 5 | Input, output/waste and reconciliation sections; historical transformation costs and output continuation | Multi-input/output/waste and exact indexed ownership checks |
| 6 | Account summary beside party register; party history navigation; grouped payments/cheques/expense evidence; separated correction zones | Account tabs, reversal kind/state fixtures and literal contracts |
| 7 | Wage/start groups, worker history, daily roster, locked/correction states, payroll summary and legacy/draft/finalized/paid presentations | Attendance controls, precise overtime and payroll state fixtures |
| 8 | Association identity/schedule groups, status/schedule/history, payment dialog and separate recoverable deletion/trash | Parent/round deletion and payment-dialog fixtures |
| 9 | Effective filter scope for all 14 modes; ignored filters remain serializable/discoverable; all 6 profitability sections; current-page print | Real source column layouts, print media/PDF and disclosure restoration |
| 10 | Cross-module source and browser checks; coverage/POST registers | See results below |

Mobile tables use compact labelled records with every field and action retained in the same DOM. Wide desktop evidence tables can scroll in a focusable region. Trace/detail section links open the existing disclosure before navigation. No essential data is removed to fit a narrow screen.

The visual authority is the Dashboard/config palette and Industrial Ledger frontmatter: canvas `#f0fdef`, surface `#ffffff`, low surface `#eaf7e9`, ink `#131e16`, olive `#36431d`/`#4d5b32`, rule `#c6c8ba`, error `#ba1a1a`; 4px controls, 6px panels, restrained borders, no decorative gradients. Private tokens and `.ledger-page` scope avoid replacing legacy global tokens. Responsive rail/drawer threshold is 1024px; form/mobile-record treatment begins below 768px. Six master screens explicitly distinguish create from edit without changing their field conditions.

## Preserved functionality and narrow presentation exception

Services, models, viewmodels, data/schema/migrations, Program.cs, routes and authorization declarations are unchanged. Existing controls, destinations, validation rules/messages, keys, versions, antiforgery, dynamic indexes and inline business scripts are retained. Financial/stock/payroll calculations and `decimal-format.js`, `workflow.js`, `site.js`, `associations.js`, `opening-inventory.js` and `login.js` are unchanged.

The only controller change is `AccountController.Denied`: the same action now returns its dedicated recovery View instead of bare Content. Its Arabic denial message, route and authorization remain unchanged. This is required to redesign the expressly requested access-denied interface.

Presentation JS adds labels/table semantics, disclosure navigation, print expansion/restoration and successful inline-party focus return. It does not set submitted values/names, disable controls or attach transaction submission handlers. Ignored report fields remain enabled and posted in GET FormData. General Prices scope follows actual ReportService: from filters displayed months by month-end; prior observed-month price history is retained. Profitability Prices has its separate calendar-month comparison behavior. No report logic was changed.

## Executed verification

- Isolated application build: **pass**, 0 warnings / 0 errors.
- `python scripts/verify-redesign-contracts.py`: **pass**, 201 protected backend/workflow/decimal sources, 85 original Razor sources, all 41 POST declarations and all 27 export hashes. The Denied renderer exception is checked exactly.
- `node --experimental-vm-modules scripts/verify-decimal-workflow.cjs`: **pass** for purchase totals, payment/decimal precision and formatter loading. Node reports its expected experimental VM warning.
- `node scripts/verify-redesign-browser.cjs`: **234 compiled Razor cases pass**; 1366/360 across 63 full-page templates, all 20 report modes and extra states; additional 768/1024 role cases. No document overflow, client exception, missing POST token, or interactive ID collision. MVC's existing generated hidden `__Invariant` markers are excluded from interactive-ID checks; binding markers are preserved.
- `node scripts/verify-redesign-interactions.cjs`: **27 groups pass**: drawer roles/Escape/Tab/backdrop/close/focus, Logout POST markup, five More links, Employee exclusions, raw decimal FormData, indexed row removal, sales nested allocation, transformation multi-rows/waste, attendance, mocked inline JSON, association dialog, login reveal, native/server validation fixtures, filter serialization and current-page PDF/disclosure restoration.
- `git diff --check`: **pass**.

Browser evidence uses installed Edge through Playwright and synthetic claims/models. It renders compiled Razor through a standalone host that cannot activate transaction endpoints. Inline create responses are mocked; login/logout credentials, actual authorization, saved history, stale/concurrent/replay handling, business invariants and database totals are **unverified**. No test is claimed as a real application transaction pass.

## Preview and tracking artifacts

- [Exact file manifest](full-redesign-changed-files.md)
- [Preview index](full-redesign-preview-index.md)
- [All 97 coverage dispositions](full-redesign-coverage.md)
- [All 41 POST declarations](full-redesign-post-register.md)
- [Viewport/state results](previews/full-redesign/browser-checks.json)
- [Interaction results](previews/full-redesign/interaction-checks.json)
- [Current-page profitability print PDF](previews/full-redesign/profitability-current-page.pdf)
- [Fixture host source](previews/full-redesign/fixture-host.cs.txt), [project](previews/full-redesign/fixture-host.csproj.txt), [source column fixtures](previews/full-redesign/fixture-report-columns.json)

Reproduction: build the application into the isolated output above; copy the saved host/project/column fixture into `$env:TEMP\inventory-redesign-preview` with filenames `Program.cs`, `Preview.csproj`, `report-columns.json`. Run that host with `--urls http://127.0.0.1:5088`. It uses this checkout's explicit root and references the sibling isolated build. Run the two browser scripts with Playwright on `NODE_PATH`; installed Edge is the default. Stop only that fixture host after review. Do not use the real application or `--self-test` against production for these checks.

## Known limitations and next task

Actual Identity responses, permission denials/direct POST access, invalid/stale/replay server redisplay and all accounting/stock/payroll/association saved outcomes require disposable-database acceptance fixtures. Screen-reader and real printer testing, large production data/performance and every native dialog combination have not been certified. All report-mode column layouts are covered, but fixture values are synthetic and are not financially consistent transaction evidence. Local Bootstrap remains a utility/runtime dependency; no Tailwind CDN, remote fonts, fixture scripts or Stitch assets were integrated into the running application.

Existing functional limitations remain: ignored general filters, cheque status filtering after paging, always-present legacy pagination next link, unused VM RequestKeys on selected legacy actions, unsaved stage Notes and unresolved overhead allocation policy. These were not silently fixed. The new interface explains supported report scope and retains existing controls and policy warnings.

Next recommended task: review these previews, then run authenticated read/navigation and all 41 POST lifecycle/precision/concurrency invariants on an explicitly disposable test database. No deployment or further business changes were performed.

## Exact changed files

This includes inherited Task 01 foundation edits retained by the full implementation. User-owned original Stitch exports are unchanged and excluded. Generated screenshots/results and the documentation listed above are additional review artifacts.

- [Controllers/AccountController.cs](../../Controllers/AccountController.cs)
- [Views/Account/Denied.cshtml](../../Views/Account/Denied.cshtml)
- [Views/Account/Login.cshtml](../../Views/Account/Login.cshtml)
- [Views/Accounts/Index.cshtml](../../Views/Accounts/Index.cshtml)
- [Views/Associations/Create.cshtml](../../Views/Associations/Create.cshtml)
- [Views/Associations/Delete.cshtml](../../Views/Associations/Delete.cshtml)
- [Views/Associations/Edit.cshtml](../../Views/Associations/Edit.cshtml)
- [Views/Associations/EditInstallment.cshtml](../../Views/Associations/EditInstallment.cshtml)
- [Views/Associations/Index.cshtml](../../Views/Associations/Index.cshtml)
- [Views/Associations/Trash.cshtml](../../Views/Associations/Trash.cshtml)
- [Views/Attendance/Create.cshtml](../../Views/Attendance/Create.cshtml)
- [Views/Attendance/Day.cshtml](../../Views/Attendance/Day.cshtml)
- [Views/Attendance/Edit.cshtml](../../Views/Attendance/Edit.cshtml)
- [Views/Attendance/Index.cshtml](../../Views/Attendance/Index.cshtml)
- [Views/Cheques/Create.cshtml](../../Views/Cheques/Create.cshtml)
- [Views/Cheques/Index.cshtml](../../Views/Cheques/Index.cshtml)
- [Views/Cheques/_ChequeManagement.cshtml](../../Views/Cheques/_ChequeManagement.cshtml)
- [Views/Customers/Details.cshtml](../../Views/Customers/Details.cshtml)
- [Views/Customers/Edit.cshtml](../../Views/Customers/Edit.cshtml)
- [Views/Customers/Index.cshtml](../../Views/Customers/Index.cshtml)
- [Views/ExpenseCategories/Edit.cshtml](../../Views/ExpenseCategories/Edit.cshtml)
- [Views/ExpenseCategories/Index.cshtml](../../Views/ExpenseCategories/Index.cshtml)
- [Views/Expenses/Create.cshtml](../../Views/Expenses/Create.cshtml)
- [Views/Expenses/Details.cshtml](../../Views/Expenses/Details.cshtml)
- [Views/Expenses/Index.cshtml](../../Views/Expenses/Index.cshtml)
- [Views/Expenses/Review.cshtml](../../Views/Expenses/Review.cshtml)
- [Views/Expenses/_TreatmentFields.cshtml](../../Views/Expenses/_TreatmentFields.cshtml)
- [Views/FinancialCorrections/Reverse.cshtml](../../Views/FinancialCorrections/Reverse.cshtml)
- [Views/Home/Index.cshtml](../../Views/Home/Index.cshtml)
- [Views/Inventory/Details.cshtml](../../Views/Inventory/Details.cshtml)
- [Views/Inventory/Index.cshtml](../../Views/Inventory/Index.cshtml)
- [Views/Inventory/Opening.cshtml](../../Views/Inventory/Opening.cshtml)
- [Views/Inventory/OpeningDetails.cshtml](../../Views/Inventory/OpeningDetails.cshtml)
- [Views/Items/Edit.cshtml](../../Views/Items/Edit.cshtml)
- [Views/Items/Index.cshtml](../../Views/Items/Index.cshtml)
- [Views/More/Index.cshtml](../../Views/More/Index.cshtml)
- [Views/Operations/Index.cshtml](../../Views/Operations/Index.cshtml)
- [Views/Payments/Pay.cshtml](../../Views/Payments/Pay.cshtml)
- [Views/Payroll/Create.cshtml](../../Views/Payroll/Create.cshtml)
- [Views/Payroll/Details.cshtml](../../Views/Payroll/Details.cshtml)
- [Views/Payroll/Index.cshtml](../../Views/Payroll/Index.cshtml)
- [Views/Production/Create.cshtml](../../Views/Production/Create.cshtml)
- [Views/Production/Details.cshtml](../../Views/Production/Details.cshtml)
- [Views/Production/Index.cshtml](../../Views/Production/Index.cshtml)
- [Views/ProductionStages/Edit.cshtml](../../Views/ProductionStages/Edit.cshtml)
- [Views/ProductionStages/Index.cshtml](../../Views/ProductionStages/Index.cshtml)
- [Views/Purchases/Create.cshtml](../../Views/Purchases/Create.cshtml)
- [Views/Purchases/Details.cshtml](../../Views/Purchases/Details.cshtml)
- [Views/Purchases/Index.cshtml](../../Views/Purchases/Index.cshtml)
- [Views/Reports/Index.cshtml](../../Views/Reports/Index.cshtml)
- [Views/Reports/Profitability.cshtml](../../Views/Reports/Profitability.cshtml)
- [Views/Sales/Create.cshtml](../../Views/Sales/Create.cshtml)
- [Views/Sales/Details.cshtml](../../Views/Sales/Details.cshtml)
- [Views/Sales/Index.cshtml](../../Views/Sales/Index.cshtml)
- [Views/Shared/Error.cshtml](../../Views/Shared/Error.cshtml)
- [Views/Shared/_BatchOutputs.cshtml](../../Views/Shared/_BatchOutputs.cshtml)
- [Views/Shared/_DocumentCancellation.cshtml](../../Views/Shared/_DocumentCancellation.cshtml)
- [Views/Shared/_DocumentLines.cshtml](../../Views/Shared/_DocumentLines.cshtml)
- [Views/Shared/_DocumentList.cshtml](../../Views/Shared/_DocumentList.cshtml)
- [Views/Shared/_Layout.cshtml](../../Views/Shared/_Layout.cshtml)
- [Views/Shared/_LoginLayout.cshtml](../../Views/Shared/_LoginLayout.cshtml)
- [Views/Shared/_PartyAccount.cshtml](../../Views/Shared/_PartyAccount.cshtml)
- [Views/Shared/_ReportScope.cshtml](../../Views/Shared/_ReportScope.cshtml)
- [Views/Shared/_ReportTable.cshtml](../../Views/Shared/_ReportTable.cshtml)
- [Views/Shared/_ScreenContext.cshtml](../../Views/Shared/_ScreenContext.cshtml)
- [Views/Shared/_Sidebar.cshtml](../../Views/Shared/_Sidebar.cshtml)
- [Views/Sorting/Create.cshtml](../../Views/Sorting/Create.cshtml)
- [Views/Sorting/Details.cshtml](../../Views/Sorting/Details.cshtml)
- [Views/Sorting/Index.cshtml](../../Views/Sorting/Index.cshtml)
- [Views/Suppliers/Details.cshtml](../../Views/Suppliers/Details.cshtml)
- [Views/Suppliers/Edit.cshtml](../../Views/Suppliers/Edit.cshtml)
- [Views/Suppliers/Index.cshtml](../../Views/Suppliers/Index.cshtml)
- [Views/WorkerAdvances/Create.cshtml](../../Views/WorkerAdvances/Create.cshtml)
- [Views/WorkerAdvances/Index.cshtml](../../Views/WorkerAdvances/Index.cshtml)
- [Views/Workers/Details.cshtml](../../Views/Workers/Details.cshtml)
- [Views/Workers/Edit.cshtml](../../Views/Workers/Edit.cshtml)
- [Views/Workers/Index.cshtml](../../Views/Workers/Index.cshtml)
- [docs/ui-ux-blueprint/feature-preservation-matrix.md](../../docs/ui-ux-blueprint/feature-preservation-matrix.md)
- [scripts/verify-redesign-browser.cjs](../../scripts/verify-redesign-browser.cjs)
- [scripts/verify-redesign-contracts.py](../../scripts/verify-redesign-contracts.py)
- [scripts/verify-redesign-interactions.cjs](../../scripts/verify-redesign-interactions.cjs)
- [wwwroot/css/ledger.css](../../wwwroot/css/ledger.css)
- [wwwroot/js/figma.js](../../wwwroot/js/figma.js)
- [wwwroot/js/ledger.js](../../wwwroot/js/ledger.js)
