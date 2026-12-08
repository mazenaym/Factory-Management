# Stitch design-to-view mapping

Audit date: 2026-10-10, Africa/Cairo. Planning only; no implementation approval recorded. Paths are repository-relative to `E:/Projects/inventory`. Export root: `docs/design-reference/stitch-export/` (not the absent top-level `design-reference/`).

## Authority and method

Existing behavior comes from `docs/ui-ux-audit/screens-and-actions.md`, `docs/ui-ux-blueprint/feature-preservation-matrix.md`, `docs/ui-ux-blueprint/page-by-page-ux.md`, and current Razor/controller contracts. Scheduling dependencies come from `docs/ui-ux-blueprint/implementation-backlog.md`. Exports are visual evidence only. Mapping uses Arabic headings, actual controls, workflows and query context; folder numbers are not screen IDs. HTML and PNG content agree on the seven page families below. A variant is a separate exported composition, not another application endpoint.

## Exact primary mappings

| Export HTML (PNG in same directory) | Existing Razor target | Audit ID / mode | Composition and identifying evidence |
|---|---|---|---|
| `docs/design-reference/stitch-export/b00_dashboard/code.html` | `Views/Home/Index.cshtml` | S27 | Mobile-style stacked dashboard, exported at 1600px; five daily actions, period presets, current stock/debt, eight activities, due events, operations/payroll disclosure |
| `docs/design-reference/stitch-export/_1/code.html` | `Views/Operations/Index.cshtml` | S36 / X05 | Desktop workbench; selected LOT, stage groups, origins/children, sorting and production alternatives |
| `docs/design-reference/stitch-export/_2/code.html` | `Views/Operations/Index.cshtml` | S36 / X05 | Mobile-style workbench at 1600px; drawer/bottom navigation, stacked selection and batch cards |
| `docs/design-reference/stitch-export/_3/code.html` | `Views/Purchases/Create.cshtml` | S47 / X06 / X11 | Desktop purchase; supplier/date, two invoice rows, paid/remainder, inline supplier dialog |
| `docs/design-reference/stitch-export/_4/code.html` | `Views/Purchases/Create.cshtml` | S47 / X06 / X11 | Narrow mobile purchase; item cards, payment disclosure, supplier overlay |
| `docs/design-reference/stitch-export/_5/code.html` | `Views/Production/Create.cshtml` | S42 / X11 | Desktop transformation; production-stage selector, input batches, good/sellable/discarded output, mass and cost panels |
| `docs/design-reference/stitch-export/_6/code.html` | `Views/Production/Create.cshtml` | S42 / X11 | Narrow mobile transformation; same conceptual sections, but fixed date/stage/item text and incomplete editing |
| `docs/design-reference/stitch-export/_7/code.html` | `Views/Attendance/Day.cshtml` | S14 | Desktop daily roster; all-present, worker statuses, partial-day/overtime/notes, recorded and locked groups |
| `docs/design-reference/stitch-export/_8/code.html` | `Views/Attendance/Day.cshtml` | S14 | Narrow mobile roster; worker fieldsets/cards, recorded and payroll-locked groups |
| `docs/design-reference/stitch-export/_9/code.html` | `Views/Reports/Index.cshtml`, via `Views/Shared/_ReportTable.cshtml` | S50 / P07 / X12 | Desktop general-report Expense mode; full general mode selector and expense event/evidence ledger |
| `docs/design-reference/stitch-export/_10/code.html` | `Views/Reports/Index.cshtml`, via `Views/Shared/_ReportTable.cshtml` | S50 / P07 / X12 | Narrow mobile Expense mode; report filters and signed original/reversal cards; selector diverges from application |
| `docs/design-reference/stitch-export/_11/code.html` | `Views/FinancialCorrections/Reverse.cshtml` | S26 / X09, Expense example | Desktop full financial reversal; original evidence, date/reason, additional confirmation overlay |
| `docs/design-reference/stitch-export/_12/code.html` | `Views/FinancialCorrections/Reverse.cshtml` | S26 / X09, Expense example | Narrow mobile reversal; original evidence, date/reason, simulated busy/toast feedback |
| `docs/design-reference/stitch-export/industrial_ledger/DESIGN.md` | No page target; candidate shared styles/components | X01 and relevant shared contracts | Design-system specification only; no shared component HTML gallery or PNG |

S50 is not S22 `Views/Expenses/Index.cshtml`: the general type selector, all filter names, profitability destination and report title establish S50. Reversal is not S25 `Views/Expenses/Review.cshtml`: it reverses the full amount instead of reviewing accounting treatment. Transformation is not S55 `Views/Sorting/Create.cshtml`: the production-stage selection and production semantics establish S42. Visual reuse for those pages requires their own preservation review; it is not an additional discovered export.

## Workflow, state and implementation dependencies

All seven pages depend on `Views/Shared/_Layout.cshtml`, `Views/Shared/_Sidebar.cshtml`, `Views/Shared/_Notifications.cshtml`, `Views/Shared/_Icon.cshtml`, `Views/Shared/_Layout.cshtml.css`, `wwwroot/css/site.css`, `wwwroot/css/figma.css`, `wwwroot/css/cairo.css`, `wwwroot/js/site.js`, `wwwroot/js/figma.js`, and `wwwroot/js/decimal-format.js`. Preserve layout-owned Bootstrap/jQuery assets and page script sections. Shell dependencies are contracts to inspect, not permission to edit them now. Finance means existing Admin/Owner checks; Employee inventory access and redirect behavior remain intact.

| Page | Existing purpose and workflow | Represented design states | Missing states/controls | Additional dependencies and planned backlog |
|---|---|---|---|---|
| S27 | GET period selection; current stock/balances independent of date range; enter five daily workflows and inspect due/activity records | Populated period/current panels; custom-date and advanced disclosure; closed drawer | Working date GET, valid debt/activity destinations; empty stock/debt/due/activity, zero/unavailable, non-Finance context | `Controllers/HomeController.cs`, `Services/WorkbenchReadService.cs` read-only; B-S27 after B00/B-X01 |
| S36 | Search q, 30/page grouped by current material stage; select numeric batchId, trace origins/children, start suggested or alternative task | Available Mixed selected; grouped lists; alternate/source disclosures; pagination illustration | Consumed selection, no matches/no batches, other selected stages including sellable waste, sale itemId action, mobile trace/search parity, real query retention | `Controllers/OperationsController.cs`, `Services/WorkbenchReadService.cs` read-only; B-S36/B-X05 after B00/B-X01 |
| S47 | Finalized purchase creates stock lots, debt and optional settlement; inline supplier retains invoice rows | Two entered items, partial payment, supplier overlay, advanced payment/notes | Genuine validation/error/retained-input/replay states, dynamic rows and totals; actual supplier save/select; overpayment/no supplier/items/100-row cases | `wwwroot/js/workflow.js`, `Views/Purchases/Create.cshtml` templates; `Controllers/PurchasesController.cs`, `Controllers/SuppliersController.cs`, `Services/PurchaseService.cs`, `ViewModels/Purchases/CreatePurchaseViewModel.cs` read-only; B-S47/B-X06/B-X11 and indexed-editor subtasks |
| S42 | Atomic finalized transformation; exact input = all outputs + discarded loss; sellable waste remains an output, historical costs carried forward | One input, good output, sellable waste, discarded loss, balanced mass; additional-cost disclosure | Selectable input batch (desktop shows fixed batch), editable CostPerKg, mobile date/stage/output selectors, row removal parity, imbalance/availability/duplicate batch/validation/replay states | `wwwroot/js/workflow.js`, existing input/output/waste templates; `Controllers/ProductionController.cs`, `Services/ProductionService.cs` read-only; B-S42/B-X11 and indexed-editor subtasks |
| S14 | GET date; one atomic save of exactly eligible unrecorded workers; show recorded and locked workers separately | Desktop missing-status row, present/absent/partial examples; recorded and locked groups on both variants; all-present interaction | Working date/POST bindings, correct limits and all row error states; no eligible workers/fully recorded/fully locked; actual save error retention | `Controllers/AttendanceController.cs`, `Services/AttendanceService.cs`, `Services/ReportService.cs` read-only; existing `#all-present` and attendance hooks in `wwwroot/js/site.js`; B-S14 after shell/form/number foundations |
| S50/P07 | Fourteen general modes, all GET filter values retained, 50/page, signed expense event dates, full evidence and current-page print | Expense originals and negative correction, expandable evidence, filter groups, paging, print trigger | Other 13 general modes and six profitability sections lack rendered designs; mobile supported mode options/filter submission/full evidence/trace link; empty/unavailable cases and proper print layout | `Views/Shared/_ReportTable.cshtml`, `Views/Shared/_Pagination.cshtml`, `Views/Shared/_SaleCostSummary.cshtml`; `Controllers/ReportsController.cs`, `Services/ReportService.cs` read-only; B-S50/B-P07/B-X12; every other P task remains separate |
| S26 | Preview eligible/blocked/completed full reversal of Expense, WorkerAdvance or AssociationPayment; Date/Reason and retained immutable original | Eligible Expense, original amount/warning, required fields; desktop confirmation markup; mobile simulated busy/success | Blocked/already-corrected evidence, other two kinds, concurrency/retry/server errors; real hidden fields; mobile reason maxlength | `Controllers/FinancialCorrectionsController.cs`, `Services/FinancialCorrectionService.cs` read-only; B-S26/B-X09 after correction/form/number foundations |

## Binding and destination adapters required before any integration

Preserve existing generated Razor names, values, hidden fields, antiforgery and native methods. Do not translate export names into new server contracts. Specifically: purchase uses `Date`, `SupplierId`, `Lines[i].ItemId/Quantity/UnitPrice`, `Paid`, `PaymentMethod`, `Notes`, `RequestKey`; production uses `Date`, `ProductionStageId`, `Inputs[i].BatchId/Quantity`, `Lines[i].ItemId/Quantity` across good and sellable sections, `WasteKg`, `WasteReason`, `CostPerKg`, `OtherDirectCost`, `Notes`, `RequestKey`; attendance uses `Date`, `Rows[i].WorkerId/Status/DayFraction/OvertimeHours/Notes`; reversal uses `Kind`, `Id`, `Version`, `RequestKey`, `Date`, `Reason`. Retain `#workflow`, `#inputs`, `#lines`, `#waste-lines`, `.remove-row`, `.quantity`, `.price`, templates, dataset and numbering hooks.

`LOT-2026-001` is a displayed batch number, not a valid substitute for numeric batch IDs in `/Operations?batchId=…`, `/Sorting/Create?batchId=…` or `/Inventory/Details/…`. Production alternatives use existing optional numeric `stageId`, not export `operation=crushing/merge`. Customer debt links go to `/Customers/Details/{id}`, not `/Accounts?customerId=…`. Dashboard activity URLs must remain model-provided `activity.Url`; do not create `/Operations/Details`, `/Payments/Details` or `/Wages/Details` endpoints to accommodate fixtures. GET pagination must retain the existing filter semantics and heuristic; unknown totals cannot become “page 1 of 4”. Logout remains the layout POST with antiforgery, not a placeholder link.

## Coverage boundary

Seven distinct S IDs have primary exported compositions; 57 of the 64 audited page endpoints have no primary screen export. Only P07 is illustrated as a ledger; P01–P06/P08–P20 do not have populated exported mode designs. A selector option or navigation link is not a screen. No login, denied/error recovery, sale/manual allocation, expense review, sorting editor, inventory/trace, payroll, association or cheque management screen export was found. Shared motifs can support later designs but cannot certify those workflows.

## Exact backlog dependencies (existing plan)

Do not collapse these into a generic styling prerequisite. Each named task remains subject to visual and implementation approval. X05 describes selected/consumed workbench variants even though the B-S36 dependency row names only the common foundations.

| Task | Existing dependency IDs |
|---|---|
| B-X01 | B00; visual and implementation approval; no C/D auto dependency |
| B-S35 | B-X01, B-X11; visual and implementation approval; no C/D auto dependency |
| B-S27 | B-X01, B-X11; visual and implementation approval; no C/D auto dependency |
| B-S36 | B-X01, B-X11; visual and implementation approval; no C/D auto dependency |
| B-S47 | B-X01, B-X11, B-X06, B-X11b; visual and implementation approval; no C/D auto dependency |
| B-S42 | B-X01, B-X11, B-X11c; visual and implementation approval; no C/D auto dependency |
| B-S14 | B-X01, B-X11, B-X11a; visual and implementation approval; no C/D auto dependency |
| B-S50 | B-X01, B-X11, B-X12; visual and implementation approval; no C/D auto dependency |
| B-P07 | B-S50, B-X12; visual and implementation approval; no C/D auto dependency |
| B-S26 | B-X01, B-X11, B-X09; visual and implementation approval; no C/D auto dependency |
