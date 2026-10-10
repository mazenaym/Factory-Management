# Factory application UX audit

Audit date: 8 October 2026. Workspace: `E:\Projects\inventory`. Status: **audit and recommendations only; no application implementation**.

## 1. Executive summary

The application already supports the requested factory journeys. Its main difficulty is maintaining context between records, lists, forms, and reports. The existing visual design, Razor layouts, Arabic typography, and single-project MVC architecture can be retained. A replacement UI or frontend framework is unnecessary.

The strongest existing patterns are purchase/sale forms with initial payment in the same submission, inline party creation, batch lineage links, preselected transformation inputs, live mass reconciliation, account balances with collection/payment actions, daily attendance in one submission, and the association installment overview. Preserve these patterns.

The highest priorities are material inventory discovery and filter retention; sale allocation clarity; payment context and return paths; payroll prerequisite guidance; cheque management/filter consistency; and actionable report records. No P0 workflow blockage was confirmed in the inspected running application. This is not certification that every POST or role-specific workflow succeeds: saves and approval operations were not performed during this audit.

### Evidence and limits

- **B**: directly observed in the current application in Chrome at `https://localhost:7212`, using an Admin session. Navigation, GET search/filter submissions, draft field changes, disclosures, and modal cancellation were exercised.
- **C**: established by source inspection. Successful save redirects, server validation, permission rules, and accounting/inventory consequences were traced without executing those writes.
- **M**: requires additional browser verification with suitable disposable records or another role. A source-based concern is not a claimed reproduction.
- Reviewed the 26 controller files, including the abstract `FactoryController`, the 85 Razor files including shared partials and view infrastructure, relevant ViewModels, read services, validation paths, and frontend scripts/styles. Controller/action coverage is listed below.
- Desktop production form was visually inspected. Mobile testing succeeded after an initial browser connection timeout, at **390 × 844**. Home, drawer open/close, inventory table containment, and operation-board discovery were inspected. Temporary viewport overrides were reset.
- Purchase draft: 100 kg × 8 displayed 800 total; initial payment 200 displayed 600 remaining. Closing the supplier modal retained the draft quantity. No supplier was created.
- Production draft: 300 kg input, 290 kg output, and 10 kg damaged waste displayed zero difference and a balanced-weight message. No transformation was submitted.
- Supplier payment Back actually returned to the customer account tab. Inventory material search and profitability section changes actually lost their material filter.
- Cheques, associations, and payroll lists were empty in the observed data. Creation forms/empty states were reviewed where visited; their record-management/approval/payment states remain C/M.
- Captured console warning/error logs were empty at the production draft, expense classification, and mobile operation-board checkpoints. This is limited to those captured checkpoints, not a full console certification.
- No purchase, sale, payment, expense, attendance, advance, payroll, cheque status, installment, reversal, delete, or restore was submitted. Routine sign-in was performed. No database/schema changes, build, migration, seeding, or test runner was invoked.
- Existing business tests in `Tests/Finance`, `Tests/Integration`, and `Tests/Payroll` were inventoried, not executed. Prior migration verification documents/test logs are historical evidence, not results of this audit.

Interaction counts below are **analyst estimates from the actual controls**, not timed usability-study results. Save and approval steps are included in the estimates although not executed. No percentage improvement or time saving has been measured.

### Top 10 problems and matching recommendations

| Rank | Problem | Priority / issue | Recommended improvement |
|---|---|---|---|
| 1 | Material inventory is indirect, and searching loses an existing material filter. | P1 / UX-01 | Give inventory a persistent entry, preserve material filters, and link to the existing aggregate stock report. |
| 2 | Sale defaults and manual allocations do not explain available stock or automatic selection; unrelated batches are offered. | P1 / UX-02 | Require an intentional material choice for new lines, explain existing FIFO behavior, and narrow manual batch choices to the line's material. |
| 3 | Payment forms lose balance/invoice context; Back loses the supplier tab. | P1 / UX-03 | Display existing balance/document context and preserve the originating record/list on cancel and success. |
| 4 | Payroll preparation gives a textual prerequisite but little help finding missing attendance or reviewing workers. | P1 / UX-04 | Link the selected week to attendance and worker accounts; clearly separate draft generation, approval, and payment. |
| 5 | Cheque management and filtered reports are separate, with inconsistent row sets and no contextual creation. | P1 / UX-05 | Provide one coherent filtered management view and focus the affected cheque after operations. |
| 6 | Several report rows cannot open the records needed to inspect/correct them. | P1 / UX-06 | Add role-appropriate detail links using record identities, preserving report context. |
| 7 | Quick actions exist principally on Home; secondary menus differ by page. | P2 / UX-07 | Reuse a compact global quick-action menu and consistent section navigation. |
| 8 | Batch continuation takes extra screens, and mobile begins with empty stage columns. | P2 / UX-08 | Offer explicit next-step links plus visible stage shortcuts; retain the workbench and advanced transformation paths. |
| 9 | General reports show irrelevant filters that may have no effect. | P2 / UX-09 | Show applicable filters by report type and explain date semantics without changing report calculations. |
| 10 | Profitability section switches discard entity filters, and monthly prices have two unclear entry points. | P2 / UX-10 | Preserve compatible filters and distinguish the two existing price reports with clear labels. |

## 2. Existing navigation and route map

Conventional routing is `{controller=Home}/{action=Index}/{id?}` in `Program.cs`; `/Purchases` and `/Purchases/Index` refer to the same list action. All non-anonymous routes require authentication. `Finance` requires Admin or Owner. Most journey routes are Finance-only. Inventory Index/Details are authenticated inventory access; opening inventory actions require Finance. Employee navigation currently exposes inventory only. Do not broaden these permissions in a UX change.

### Actual visible structure

```text
الرئيسية /
  Quick actions: purchase, operation workbench, sale, expense, payment
  Stock: /Inventory and /Inventory?itemId={id}
  Follow-up: party accounts, focused cheques/associations when present
الوارد /Purchases
  Create → Details → supplier account / payment / output batch / workbench
التشغيل /Operations
  Available batches → selected batch → sorting / production / sale of material
  Collapsed "السجلات والمخزون" → /Inventory /Sorting /Production
الصادر /Sales
  Create → Details → customer account / payment / allocations / source batches
الحسابات /Accounts (customers by default)
  العملاء /Accounts | الموردين /Accounts?tab=suppliers
  المصاريف /Expenses | الشيكات /Cheques | الجمعيات /Associations
  Party row → account / payment; new party → customer/supplier Edit form
العمال /Workers
  Daily attendance /Attendance/Day; generate payroll /Payroll/Create
  Worker creation; attendance history; advances; payroll history
التقارير /Reports (Inventory by default)
  14 report types; separate multi-purpose /Reports/Profitability link
الإعدادات والمزيد /More
  /Items /ProductionStages /ExpenseCategories /Reports /Inventory
```

Operations secondary navigation is visible on Inventory/Sorting/Production, but collapsed on Operations. Worker secondary navigation on child pages has four entries, while Workers has separate primary actions and a different row of links. Account navigation is shared, but customer/supplier master lists are not explicit entries in it. Financial corrections are contextual links, not a standalone searchable correction register.

### Controller/action inventory

`{id}` means an existing record. GET forms with no ID create new master records. POST actions listed here are existing operations, not suggested new actions.

| Controller / exact file in `Controllers/` | GET routes and entry purpose | POST actions | Views in `Views/` |
|---|---|---|---|
| `AccountController.cs` | `/Account/Login`, `/Account/Denied` | Login, Logout | `Account/Login.cshtml`; Denied returns plain text |
| `HomeController.cs` | `/`, `/Home/Index`, `/Home/Error` | None | `Home/Index.cshtml`, `Shared/Error.cshtml` |
| `PurchasesController.cs` | `/Purchases`, `/Purchases/Create`, `/Purchases/Details/{id}` | Create, Cancel | `Purchases/Index.cshtml`, `Create.cshtml`, `Details.cshtml` |
| `SalesController.cs` | `/Sales`, `/Sales/Create?itemId=`, `/Sales/Details/{id}` | Create, Cancel | `Sales/Index.cshtml`, `Create.cshtml`, `Details.cshtml`; `_SaleSources.cshtml` |
| `OperationsController.cs` | `/Operations?batchId=&q=&page=` | None | `Operations/Index.cshtml` |
| `SortingController.cs` | `/Sorting`, `/Sorting/Create?batchId=`, `/Sorting/Details/{id}` | Create, Cancel | `Sorting/Index.cshtml`, `Create.cshtml`, `Details.cshtml` |
| `ProductionController.cs` | `/Production`, `/Production/Create?batchId=&stageId=`, `/Production/Details/{id}` | Create, Cancel | `Production/Index.cshtml`, `Create.cshtml`, `Details.cshtml` |
| `InventoryController.cs` | `/Inventory?itemId=&q=&page=`, `/Inventory/Details/{id}`, `/Inventory/Opening`, `/Inventory/OpeningDetails/{id}` | Opening, ReverseOpening | `Inventory/Index.cshtml`, `Details.cshtml`, `Opening.cshtml`, `OpeningDetails.cshtml` |
| `AccountsController.cs` | `/Accounts?tab=customers|suppliers&q=&page=` | None | `Accounts/Index.cshtml` |
| `CustomersController.cs` | `/Customers`, `/Customers/Edit/{id?}`, `/Customers/Details/{id}` | Edit, CreateInline (JSON) | `Customers/Index.cshtml`, `Edit.cshtml`, `Details.cshtml` → shared party account |
| `SuppliersController.cs` | `/Suppliers`, `/Suppliers/Edit/{id?}`, `/Suppliers/Details/{id}` | Edit, CreateInline (JSON) | `Suppliers/Index.cshtml`, `Edit.cshtml`, `Details.cshtml` → shared party account |
| `PaymentsController.cs` | `/Payments/Pay?partyId=&documentId=` | Pay, CancelPayment | `Payments/Pay.cshtml`; cancellations in `Shared/_PartyAccount.cshtml` |
| `ExpensesController.cs` | `/Expenses`, `/Expenses/Create`, `/Expenses/Details/{id}`, `/Expenses/Review/{id}` | Create, Review | `Expenses/Index.cshtml`, `Create.cshtml`, `Details.cshtml`, `Review.cshtml`, `_TreatmentFields.cshtml` |
| `ChequesController.cs` | `/Cheques?from=&to=&page=&focusId=`, `/Cheques/Create` | Create, ChangeStatus | `Cheques/Index.cshtml`, `Create.cshtml`, `_ChequeManagement.cshtml` |
| `AssociationsController.cs` | `/Associations?month=&page=&focusId=&q=`, `/Associations/Create`, `/Associations/Edit/{id}`, `/Associations/EditInstallment/{id}`, `/Associations/Delete/{id}`, `/Associations/DeleteInstallment/{id}`, `/Associations/Trash` | Create, Edit, EditInstallment, ConfirmDelete, Restore, PayInstallment | `Associations/Index.cshtml`, `Create.cshtml`, `Edit.cshtml`, `EditInstallment.cshtml`, `Delete.cshtml`, `Trash.cshtml` |
| `FinancialCorrectionsController.cs` | `/FinancialCorrections/Reverse?kind=Expense|WorkerAdvance|AssociationPayment&id=` | Reverse | `FinancialCorrections/Reverse.cshtml` |
| `WorkersController.cs` | `/Workers?q=&page=`, `/Workers/Edit/{id?}`, `/Workers/Details/{id}` | Edit | `Workers/Index.cshtml`, `Edit.cshtml`, `Details.cshtml` |
| `AttendanceController.cs` | `/Attendance`, `/Attendance/Create`, `/Attendance/Day?date=`, `/Attendance/Edit/{id}` | Create, Day, Edit | `Attendance/Index.cshtml`, `Create.cshtml`, `Day.cshtml`, `Edit.cshtml` |
| `WorkerAdvancesController.cs` | `/WorkerAdvances`, `/WorkerAdvances/Create?workerId=` | Create | `WorkerAdvances/Index.cshtml`, `Create.cshtml` |
| `PayrollController.cs` | `/Payroll?page=`, `/Payroll/Create`, `/Payroll/Details/{id}` | Create, FinalizePayroll, MarkPaid, Adjust | `Payroll/Index.cshtml`, `Create.cshtml`, `Details.cshtml` |
| `ReportsController.cs` | `/Reports?type=&from=&to=&page=&q=&itemId=&partyId=&workerId=&categoryId=&status=`, `/Reports/Profitability?section=&from=&to=&itemId=&stage=&supplierId=&customerId=&batchId=&page=` | None | `Reports/Index.cshtml`, `Profitability.cshtml` |
| `MoreController.cs` | `/More` | None | `More/Index.cshtml` |
| `ItemsController.cs` | `/Items?q=&page=`, `/Items/Edit/{id?}` | Edit | `Items/Index.cshtml`, `Edit.cshtml` |
| `ProductionStagesController.cs` | `/ProductionStages?q=&page=`, `/ProductionStages/Edit/{id?}` | Edit | `ProductionStages/Index.cshtml`, `Edit.cshtml` |
| `ExpenseCategoriesController.cs` | `/ExpenseCategories?q=&page=`, `/ExpenseCategories/Edit/{id?}` | Edit | `ExpenseCategories/Index.cshtml`, `Edit.cshtml` |
| `FactoryController.cs` | Abstract helper, no page | Attempt supplies success/error handling | `Shared/_Notifications.cshtml` displays TempData |

Shared infrastructure: `_Layout.cshtml`, `_LoginLayout.cshtml`, `_Sidebar.cshtml`, `_AccountsNav.cshtml`, `_Notifications.cshtml`, `_Pagination.cshtml`, `_DocumentList.cshtml`, `_DocumentLines.cshtml`, `_DocumentCancellation.cshtml`, `_BatchOutputs.cshtml`, `_PartyAccount.cshtml`, `_ReportTable.cshtml`, `_TransformationCosts.cshtml`, `_SaleCostSummary.cshtml`, `_Icon.cshtml`, `_ValidationScriptsPartial.cshtml`, `_ViewStart.cshtml`, and `_ViewImports.cshtml`. The current association Index uses its own overview/modal; `_AssociationManagement.cshtml` is an older partial and is not its active management surface. `Home/Privacy.cshtml` has no corresponding Home action and is not counted as an accessible feature. Do not add it to navigation merely because the file exists.

### Search and filter behavior actually implemented

| Surface | Current support and important limits |
|---|---|
| Document lists | Number/party name plus dates; document-number lookup enters details. Sorting/Production share the party-oriented search prompt although their documents principally identify a stage. |
| Operations | Batch number, material, or original supplier; available batches only; 30 rows paginated before stage grouping. Stage counts explicitly describe the current page, not the entire stock. |
| Inventory | Material ID accepted in the route; text searches number/material; 50 rows; includes exhausted batches. No visible material picker, selected-material chip, or aggregate balance on this list. |
| Accounts | Name search within customer/supplier tab; debt ordering and per-party payment links. Master customer/supplier lists separately support name search/archive visibility. |
| Workers/catalogs | Name search, 50 rows. Worker row already links advance/account/attendance. Item list does not show code, category, or material stage. |
| Attendance/Advance/Expense/Cheque lists | Generic report table; filter controls require going to Reports. Some filtered report rows cannot return to the relevant action surface. |
| Associations | Month overview, name search, 12 association cards/page, focused association support, valid last-page handling. Month overview covers all associations, not just searched cards. |
| Profitability | Six sections with entity/date filters and accurate RowCount pagination; section links currently retain dates only. Source filter identifies purchase/opening **roots**, not arbitrary intermediate batches. |

## 3. User journey audit

### Counting method

Each link/button activation, select choice, or field fill counts as one interaction. A search is two interactions (fill + submit). Expanding a disclosure counts as one. Reading, scrolling, individual keystrokes, authentication, and automatic redirects are excluded. `N` counts navigation/submit/confirmation interactions, `F` counts mandatory scenario field edits, `T=N+F`. Defaults such as today's date are accepted only for the stated scenario. Counts are minimum routes from the stated starting page, with a known record on the first page; optional search adds two and subsequent result-page moves add one each. Client-side balanced drafts are not evidence that server validation accepts a POST.

| # / journey | Starting page and current route sequence | Estimated interactions | Findings and simpler journey | Evidence / related issues |
|---|---|---|---|---|
| 1 Purchase + initial supplier payment | Home → quick purchase `/Purchases/Create` → choose supplier/material, enter kg/price/Paid → Save → purchase Details. | N2 + F5 = **7**; entering from Purchases list adds 1; inline new supplier adds modal/open/name/save = 3, phone optional. | Combined entry is already good. Material defaults to the first active alphabetical item; quantity/price labels are not programmatically associated. Payment method/notes are available in disclosure. Keep single save and current Details redirect; make material choice explicit and offer contextual next action on output batches. No extra payment page required. | B draft; C save. UX-08,16,19 |
| 2 Find purchase batch and begin sorting | Purchases list → known document Details → output “تشغيل / متابعة” → `/Operations?batchId=` → sort link → `/Sorting/Create?batchId=`. | To reach form: **4** navigation actions; search adds 2. With one zero-loss output, choose item/kg and Save: N5 + F2 = **7**; nonzero operation cost +1. | Source/weight context exists, but record → workbench → form is redundant for a known next task. Suggest a direct “فرز هذه الدفعة” link beside retained workbench/trace links. Date/input kg are prefilled, output fields remain explicit. Depleted purchase batches have no continuation button; use existing descendant trace rather than implying the batch disappeared. | C; mixed stock exhausted in observed data, no live sort save. UX-08,06 |
| 3 Continue crushing and granulation | Sorting Details → output workbench → Production/Create with suggested crusher → Save → Production Details → output workbench → Production/Create with granulator → Save. | For two zero-loss single-output stages with each new cost entered: N6 + F6 = **12**; changing inputs, waste/reason, or absent stage suggestion adds interactions. | Prefilled input/available quantity and suggested stage work. Each stage still requires an extra workbench visit. “تشغيل”, “تصنيع”, and “خرازة/التحبيب” vary. All active output materials are offered without stage context. Keep configurable/merge paths accessible and avoid enforcing a new stage rule. Direct next-stage links reduce N6 to N4; do not skip the two independent submissions. | B granulation form and balanced draft; C crusher/save path. UX-08,16,19 |
| 4 Remaining stock for a material | Home top-five material → `/Inventory?itemId=`; otherwise Home → Inventory → search material. Aggregate alternative: Reports default Inventory → select material → submit. | Top-five detail list **1**; general batch search **3**; exact aggregate via Reports N2 + F1 = **3**. | Filter is not visible; text search drops itemId (B). Batch list lacks material total, and available kg is offscreen initially on mobile. Keep batch history but show selected material and a link to the existing aggregate report. A stock-report material row should open its batch list. | B filter-loss/mobile; C aggregation. UX-01,06,20 |
| 5 Sale + initial collection | Home quick sale → `/Sales/Create` → choose customer/material, kg/price/Paid → Save → sale Details. | N2 + F5 = **7**; manual one-batch allocation adds expand/add/select/quantity = **4**. | Already one submission. Default PET raw in observed data had no stock; manual allocation displayed batches of unrelated materials. Stock availability/FIFO behavior are not explained in the form. Workbench sale link preselects **itemId only**, not the chosen batch. Explain this; never silently change FIFO to batch-specific selling. | B fields/allocation list; C automatic allocation/save. UX-02,16 |
| 6 Find customer + collect debt | Home → Accounts customer tab → optional search → row collect `/Payments/Pay?partyId=` → amount → Save → customer ledger. | N3 + F1 = **4**; search +2; inspecting ledger first +1. | Direct collection exists. Balance disappears on the form, and party remains reselectable outside invoice context. Keep general payments, but provide party/balance context, an intentional change-party control, and clear “تحصيل من العميل” wording. Back should preserve searched list or ledger. | B account/form shape; C customer save. UX-03,12 |
| 7 Find supplier + pay balance | Home → Accounts → Suppliers tab → optional search → row pay → amount → Save → supplier ledger. | N4 + F1 = **5**; search +2; Home largest-debt link → ledger pay shortens N to3. | Balance visible on Accounts but absent at payment entry. Back actually lands on customers. Invoice-specific payments also omit visible invoice number/outstanding context. Preserve supplier tab/search and document context; retain separate party-wide and document-linked payments. | B supplier pay/back; C save. UX-03 |
| 8 Factory expense | Home quick expense → `/Expenses/Create` → category, amount, description, explicit accounting treatment → Save → Details. | N2 + F4 = **6**. Direct treatment additionally needs operation, reference, and inclusion confirmation: **9** total; batch/notes optional. | Accounting treatment is essential, not a removable field. Notes appear before required description; classification vocabulary is complex. Direct fields already reveal on selection and batch choices are restricted by operation. Put core fields first; add short examples approved by the accounting owner, without a default classification or duplicate cost entry. Back currently goes to Accounts regardless of entry. | B disclosure/operation fields; C save. UX-17,13,16 |
| 9 Daily attendance | Home → Workers → Attendance/Day → select statuses or “تحديد الكل حاضر” → Save → same dated day. | All-present: N4 + F0 = **4**; per-worker status entry: N3 + Fw = **3+w**; historical date adds 2. Partial day adds disclosure + fraction =2 beyond choosing status. | Bulk entry and recorded/locked separation are good. Partial choice leaves required fraction inside closed details with default 0.5. Recorded-worker anchor links point to roster IDs that no longer exist for recorded workers. Reveal the fraction when partial is chosen; link recorded workers to their existing correction record. | B all-present/partial draft and recorded day; C save/locks. UX-11,16 |
| 10 Worker advance | Home → Workers → row “سلفة” → `/WorkerAdvances/Create?workerId=` → amount → Save → advance list. | N3 + F1 = **4**; name search +2; worker not preselected adds1. | Worker preselection is already present. No form cancel link; save leaves the worker context for a generic report list. Keep the advance list accessible and return to a worker account when created from it; use explicit “حفظ السلفة”. Worker picker is not searchable. | C; worker list links observed. UX-13,14,16,19 |
| 11 Calculate/approve weekly payroll | Home → Workers → payroll Create → choose start/workdays → generate draft → Details → review → approve. MarkPaid is a later separate action. | N4 + F2 = **6** through approval; MarkPaid +1; each adjustment disclosure/amount/reason/save +4. | Generation depends on complete attendance; service names the first missing worker, but form lacks week-specific recovery links/readiness. Draft review table has worker names without account links; approval is above the detailed rows. Add attendance links and a review reminder at approval, retaining existing validation, locks, and explicit payment. No automatic approval/payment. | B create/empty list; C/M draft, errors, approval. UX-04,06,13 |
| 12 Record/manage cheques | Home → Accounts → Cheques → Create → enter party, amount, reference, bank, due date → Save → Index → open pending cheque → select state → Confirm. | Create N4 + F5 = **9**; management from Index N2 + F1 = **3**; choose issue date +1. | Creation picker lacks search/type context; no cancel; no party/document prefill path. Filtering moves to a non-actionable report. Index management and report table use different order/filter queries. Status submit returns unfiltered first page. Preserve pending-only transitions and cashing semantics; show explicit cheque identity/amount before Confirm. | B empty list/create; C/M status/filter behavior. UX-05,13,16 |
| 13 Association installments | Home → Accounts → Associations → due installment Pay button → modal review/optional partial amount → Save → Index with month/page/focus. Edits/deletes/trash are separate accessible links. | Full default installment N4 + F0 = **4**; partial amount +1; another month fill/submit +2; search +2. | This is already a strong task-oriented screen: due dates, remaining, partial payments, next installment, restore. Pay loses q; edits/reversal return lose month/query context. Do not invent payout receipt registration: the turn label explicitly is not receipt confirmation. Preserve modal/full history and restore access. | B empty overview; C/M record/modal/payment states. UX-18,12 |
| 14 Material/batch profitability | Home → Reports → Profitability default Material → select item → results; Source section → source root → results for batch. From batch Details, no direct report link. | Material N3 + F1 = **4**; Source N4 + F1 = **5**; optional dates +2. | Material and root batch meaning differ. Intermediate batch is not a supported root filter. Provide existing section links from material context; for source batches link directly to Source, for transformed batches provide explicit original-source selection via lineage. Preserve saved-cost/source attribution notices. | B report/filters; C source semantics. UX-06,10 |
| 15 Monthly purchase/selling price comparison | Home → Reports → choose Prices/material/from/to → submit. Alternate: Profitability → Prices section → item/dates → results. | General report N2 + F4 = **6**; profitability alternative N4 + F3 = **7**. | Two related reports have different filter/attribution semantics. Do not silently consolidate their calculations. Section switch drops material; ordinary report shows worker/category/cheque controls irrelevant to Prices. Clearly label existing weighted monthly price comparison versus source-filtered profitability price view. | B report controls/filter reset; C calculations. UX-09,10 |
| 16 Find/correct transaction where permitted | Document list → search → Details → cancellation disclosure → reason/confirmation → Cancel; payment: account → full-account disclosure → payment disclosure → reason → native confirm/cancel; expense/advance/installment payment → reversal preview → reason/date → Reverse. | Known document from Home: N5 + F1 = **6**; search +2. Known customer payment: N6 + F1 = **7** (supplier +1). Known expense via list: N4 + F1 = **5** with default valid date. Other branches vary by entry/search. | No unrestricted edit exists for posted financial/material transactions. Paths differ and report rows often have no record link. Make permitted actions and block reasons discoverable; distinguish cancel/reverse/attendance correction/master edit. Do not bypass used-batch, payroll, cheque, date, reason, or concurrency restrictions. No unified "edit any transaction" button. | C/M; correction submissions not performed. UX-06,12,13,18 |

Counts assume the user's intended operation has a valid date, stock, permissions, and all prerequisites. They do not imply that zero cost, zero loss, future attendance, or arbitrary output combinations should be accepted as business policy. The actual services remain authoritative.

## 4. Prioritized usability issues

Severity: P0 blocked/inaccessible; P1 important daily task difficult; P2 confusing/unnecessarily slow; P3 minor. Each record below names exact files/routes, current path, simpler path, minimal future change, and risk. No changes in this section have been implemented.

### UX-01 — P1: inventory context is difficult to find and lost on search [B/C]

**Files/routes:** `Views/Shared/_Sidebar.cshtml`, `Views/Operations/Index.cshtml`, `Views/Inventory/Index.cshtml`, `Controllers/InventoryController.cs` Index; `/Inventory?itemId=&q=`; existing `/Reports?type=Inventory&itemId=`.

**Current:** Home material link shows only that material; searching `LOT` submits q alone and displays unrelated materials. Sidebar has no Finance inventory entry, and workbench inventory is in a disclosure. No material total appears on the batch list.

**Simpler:** persistent inventory entry → material scope visible → search inside that scope → aggregate or batch detail.

**Minimal change:** preserve itemId in GET form; provide visible selected-material/reset control and direct existing aggregate-report link. Add the Inventory entry without removing other destinations. A material picker/read-only total would need a small read-model extension, not new valuation logic.

**Risk:** low for links/query retention; medium for read-model totals. Do not show a page subtotal as entire stock, remove exhausted history, or expose financial values to Employee.

### UX-02 — P1: sales stock/allocation choices are unclear [B/C]

**Files/routes:** `Views/Sales/Create.cshtml`, `wwwroot/js/workflow.js`, `Controllers/SalesController.cs` Create, `Services/SalesService.cs`, `Views/Operations/Index.cshtml`; `/Sales/Create?itemId=`.

**Current:** a material is already selected on entry, regardless of available stock. Optional allocations list all available materials' batches. Choosing sale from a batch sends itemId only; automatic allocation sorts eligible stock by date then ID.

**Simpler:** choose material intentionally → see stock/date context → use existing automatic allocation or intentionally choose matching batches → enter initial collection → save.

**Minimal change:** empty choice for genuinely new unselected lines; searchable material selector; explain automatic oldest-first selection and that workbench sale selects a material. Add material metadata to batch options and filter per line while preserving submitted invalid values for correction.

**Risk:** medium: preserve field names/index renumbering, manual allocation support, selected values on errors, sale date eligibility, FIFO order, and RequestKey. Do not silently clear a populated allocation when its material changes; ask for explicit draft correction.

### UX-03 — P1: payment context and return destination are lost [B/C]

**Files/routes:** `Views/Payments/Pay.cshtml`, `Controllers/PaymentsController.cs` Pay, `Views/Purchases/Details.cshtml`, `Views/Sales/Details.cshtml`, `Views/Shared/_PartyAccount.cshtml`; `/Payments/Pay?partyId=&documentId=`, `/Accounts?tab=suppliers`, party/document Details.

**Current:** list balance or invoice context → payment form without balance/document number → Save to party ledger. Back always points to `/Accounts`; supplier Back was reproduced landing on customers. Generic “حفظ المبلغ” does not identify collect/pay.

**Simpler:** initiating account/invoice → contextual form → return to that record or searched tab, with a ledger link available.

**Minimal change:** use existing ledger/document reads to display contextual values; preserve origin with a local allowlisted return destination; explicit Arabic action labels. General party-wide payments must remain available, and document linkage must remain visible.

**Risk:** medium: never introduce an unapproved maximum debt limit, reinterpret overpayments/credits, reallocate payments, or trust a client balance. Validate return destination and authorization server-side; carry it through validation failures.

### UX-04 — P1: payroll prerequisite/review recovery is weak [C/M]

**Files/routes:** `Views/Payroll/Create.cshtml`, `Views/Payroll/Details.cshtml`, `Controllers/PayrollController.cs`, `Services/PayrollService.cs`, `Views/Attendance/Day.cshtml`; `/Payroll/Create`, `/Payroll/Details/{id}`, `/Attendance/Day?date=`.

**Current:** choose week → generation fails if required attendance is incomplete → generic summary/name → independently find days. Details' worker names are plain text; approval precedes detailed rows.

**Simpler:** selected week → explicit attendance links/checklist → existing draft → linked worker review → explicit approval → separate payment.

**Minimal change:** first add selected-week attendance links and worker account links; add a read-only readiness summary only using the same eligibility/prerequisite definitions as the service. Explain that the review button creates a persisted draft.

**Risk:** medium/high for readiness if it duplicates calculation rules; low for links/copy. Do not predict a payable total in JavaScript, alter WorkingDays, unlock attendance, regenerate overlapping payroll, auto-approve, or combine approval with MarkPaid.

### UX-05 — P1: cheque filtering and management do not share context [C/M]

**Files/routes:** `Controllers/ChequesController.cs` Index/Create/ChangeStatus, `Views/Cheques/Index.cshtml`, `Create.cshtml`, `_ChequeManagement.cshtml`, `Services/ReportService.cs` Cheque branch, `Views/Reports/Index.cshtml`; `/Cheques`, `/Reports?type=Cheque`.

**Current:** management rows are latest by ID and ignore from/to; displayed report rows filter by due date and sort by due date. Report status filtering occurs **after** Skip/Take, potentially producing empty/sparse pages while matching records are later. Filtered rows lack links to focused management. Creation and status updates return to unfiltered Index.

**Simpler:** searchable/filtered cheque list → open exact pending cheque → review selected transition → return to same list and focused cheque.

**Minimal change:** first link report rows to existing `/Cheques?focusId={id}#cheque-{id}` and preserve local filter/focus after actions. A later read-only query change can apply existing filters before pagination and use a consistent row identity set; treat this as a separate reviewed task.

**Risk:** medium: read-query changes must preserve due-date semantics and all pending/cashed/returned/cancelled states. Keep the existing rule that registration alone does not pay debt; do not bypass pending-only transitions or auto-cash.

### UX-06 — P1: report and movement rows lack contextual record links [C; report table B]

**Files/routes:** `Services/ReportService.cs`, `ViewModels/Reports/ReportPageViewModel.cs`, `Views/Shared/_ReportTable.cshtml`, `Views/Inventory/Details.cshtml`, `Views/Sales/_SaleSources.cshtml`, `Views/Payroll/Details.cshtml`; `/Reports?type=Purchase|Sorting|Production|Waste|Inventory|Balances|Payroll|Cheque|Association`, batch/party/document Details.

**Current:** user finds report number/name → manually navigates to another list and searches again. General Sale/Expense/Attendance/Advance reports already have action links; the others generally do not. Inventory movement document numbers are plain text. Sale source document/supplier names do not link to their records.

**Simpler:** report/movement → exact existing detail/account/batch → permitted action → return to filtered report.

**Minimal change:** extend existing ActionLinks with actual IDs, or narrowly add typed link metadata where multiple entities appear. Reuse `DocumentLinks`, not parsed display strings. Keep all columns and print data.

**Risk:** low/medium: permissions on destinations, correct source-vs-output IDs, stable row/link alignment, and filter retention. Inventory grouping currently uses material name; ambiguous duplicate names need an ID-safe read projection rather than guessing an item ID. No business totals should change.

### UX-07 — P2: inconsistent navigation and quick-action availability [B/C]

**Files/routes:** `Views/Shared/_Layout.cshtml`, `_Sidebar.cshtml`, `_AccountsNav.cshtml`, `Views/Home/Index.cshtml`, `Views/Workers/Index.cshtml`, `Views/Operations/Index.cshtml`, `wwwroot/js/figma.js`; all authenticated page families.

**Current:** quick actions on Home; different section menus elsewhere; Inventory behind Operations disclosure; payroll label sometimes means list and sometimes create. Breadcrumb is app/title text rather than a record hierarchy. Customer/supplier master maintenance entry is unclear.

**Simpler:** existing sidebar plus consistent sections and one “إجراء جديد” menu available wherever authorized; list/create distinction visible.

**Minimal change:** reuse existing routes/icons/button styles in a Razor partial; keep section destinations visible, preserve settings/catalogs and master lists, and make active path/tab state consistent.

**Risk:** low/medium: role checks, keyboard focus, drawer behavior, active states on query tabs, and mobile vertical crowding. No new routes or SPA are required.

### UX-08 — P2: extra continuation screens and poor mobile stage discovery [B/C]

**Files/routes:** `Views/Shared/_BatchOutputs.cshtml`, `Views/Operations/Index.cshtml`, `Views/Inventory/Details.cshtml`, `Views/Sorting/Create.cshtml`, `Views/Production/Create.cshtml`, `Services/WorkbenchReadService.cs`, `wwwroot/css/figma.css`; `/Operations?batchId=`, `/Sorting/Create?batchId=`, `/Production/Create?batchId=&stageId=`.

**Current:** output → selected workbench → next-stage form. Mobile board was 343 px wide with 1710 px scrollable content: first two empty columns appeared before all available batches. “كمّل التشغيل” for Other/waste leads to selected workbench whose primary action is sale; transformation alternatives remain in a disclosure. Stage suggestion depends on configured Arabic stage names.

**Simpler:** known output → explicit next-stage form; board → visible stage shortcuts with counts → chosen column/list. Keep overview, batch trace, merge, other-stage operations, and sale accessible.

**Minimal change:** reuse one presentation helper/partial for contextual actions using existing stage suggestions; provide keyboard-accessible stage anchors and visible horizontal-scroll guidance. Do not hide empty stages or omit Other/waste. Add clear links for configurable alternative operations.

**Risk:** medium: do not enforce a new stage sequence, assume every material is PET, assume names always match, or sell a specific batch without explicit allocations. Counts must remain labelled as page-scoped until a separate read-only count is justified.

### UX-09 — P2: irrelevant report filters imply capabilities they do not have [B/C]

**Files/routes:** `Views/Reports/Index.cshtml`, `Controllers/ReportsController.cs` Index, `Services/ReportService.cs`; `/Reports?type=`.

**Current:** Inventory shows worker/category/cheque filters; those choices are submitted but do not restrict inventory. Similar irrelevant fields appear for other reports. Date semantics vary across current inventory, balances, documents, and due-date records.

**Simpler:** select report → see supported filters and date meaning → results, with advanced applicable filters available.

**Minimal change:** a display-only applicability map; show common controls and disclose supported advanced controls. Reset unsupported query parameters explicitly when switching report type, with a visible explanation; all underlying features retain another accessible report path.

**Risk:** medium: preserve compatible filters and distinguish due dates from transaction dates/current stock. Do not invent unsupported filtering or recalculate historical closing stock.

### UX-10 — P2: profitability loses entity filters; prices have unclear alternatives [B/C]

**Files/routes:** `Views/Reports/Profitability.cshtml`, `Views/Reports/Index.cshtml`, `Services/ProfitabilityReportService.cs`, `Services/ReportService.cs`; `/Reports/Profitability?section=`, `/Reports?type=Prices`.

**Current:** item-filtered Material → Prices section link retains dates only → all items. Two price destinations differ in saved-cost/source filtering semantics, but long landing-page copy obscures the choice. No profitability shortcut exists on relevant inventory records.

**Simpler:** contextual report → move among compatible sections with entity scope preserved; explicit source/period reset when required.

**Minimal change:** construct section links with compatible existing filter fields. For Expenses, omit unsupported entity filters with a visible “مصروفات المصنع للفترة” scope notice; for Valuation omit customer filter. Add labelled report links, keeping both price reports.

**Risk:** medium: do not feed intermediate batchId to a root-only filter, silently attribute factory overhead, or present gross margin as factory net profit. Preserve historical cost/attribution notices.

### UX-11 — P2: partial attendance input and recorded-worker links are misleading [B/C]

**Files/routes:** `Views/Attendance/Day.cshtml`, `Views/Workers/Index.cshtml`, `Views/Workers/Details.cshtml`, `wwwroot/js/site.js`, `ViewModels/Workers/DailyAttendanceRowViewModel.cs`; `/Attendance/Day#worker-{id}`, `/Attendance/Edit/{id}`.

**Current:** selecting “جزء من اليوم” leaves fraction closed at default 0.5. The roster ID exists only for unrecorded workers; recorded-worker attendance links target a missing anchor. Summary validation is not visibly associated with every roster row.

**Simpler:** partial status → fraction visible for review; recorded worker → its existing correction/history; locked day → explicit read-only explanation.

**Minimal change:** reveal the existing fraction control on status change, add row-level labels/errors, and render recorded IDs or point to the exact attendance record where available.

**Risk:** low/medium: do not change fraction normalization, saved data, atomic daily-save behavior, expected-worker checks, or payroll locks. Never silently mark everyone present on page load.

### UX-12 — P2: corrections are buried and inconsistently named [C/M]

**Files/routes:** `Views/Shared/_PartyAccount.cshtml`, `_DocumentCancellation.cshtml`, `Views/FinancialCorrections/Reverse.cshtml`, `Views/Expenses/Details.cshtml`, `Views/Workers/Details.cshtml`, `Views/Associations/Index.cshtml`; account Details, document Cancel, financial Reverse.

**Current:** recent party payment has no view link; full history and payment details must both be expanded to find cancellation. Financial reversal returns to its preview, whose Back points to a generic register. Posted-record correction options vary legitimately but are hard to distinguish.

**Simpler:** recent entry → matching history section/action → preview/explanation → allowed existing correction → original record and replacement-entry link.

**Minimal change:** add anchors/permitted contextual links, separate visible account-history headings, and explain “إلغاء المستند”, “إلغاء السداد”, and “عكس الأثر المالي”. Keep evidence/history and reasons visible.

**Risk:** medium/high: cancellation of a document is not cancellation of its payments; financial reversal is not inventory/cost repricing. Existing blocks, dates, version tokens, and required reasons remain authoritative. Do not promise unrestricted edits or a cost-correction workflow that is not implemented.

### UX-13 — P2: create forms lack consistent cancel/back [B/C]

**Files/routes:** `Views/Cheques/Create.cshtml`, `Views/Associations/Create.cshtml`, `Views/WorkerAdvances/Create.cshtml`, `Views/Attendance/Create.cshtml`, `Views/Payroll/Create.cshtml`, `Views/Workers/Edit.cshtml`, `Views/Customers/Edit.cshtml`, `Views/Suppliers/Edit.cshtml`, `Views/Items/Edit.cshtml`, `Views/ProductionStages/Edit.cshtml`, `Views/ExpenseCategories/Edit.cshtml`, `Views/Expenses/Create.cshtml`.

**Current:** many forms have Save only; users use browser Back or broad navigation. Expense header Back and footer Back point to different sections. “فتح أحدث نسخة” on concurrency-aware edits is refresh, not cancel, and can discard draft fields.

**Simpler:** every form → clearly labelled local cancel destination; separate explicit reload-latest action after conflicts.

**Minimal change:** common footer/back presentation and context-preserving GET links. Preserve existing refresh behavior with clear draft-loss wording. Add an unsaved-draft prompt only to edited forms where leaving risks meaningful work.

**Risk:** low/medium: correct targets, local return validation, no GET business writes, and no interference with successful POST or native validation.

### UX-14 — P2: successful master/advance operations drop origin context [C/M]

**Files/routes:** `Controllers/CustomersController.cs` Edit, `Controllers/SuppliersController.cs` Edit, `Controllers/WorkersController.cs` Edit, `Controllers/WorkerAdvancesController.cs` Create; corresponding Edit/Create views; `/Accounts`, party/worker Details, master indexes.

**Current:** new party started in Accounts redirects to separate master Index; worker-context advance redirects to generic advances. Editing a worker/party returns to list rather than the originating account.

**Simpler:** initiating account/list → save → same context with clear success and view/edit actions.

**Minimal change:** local allowlisted return context carried through GET, hidden form state, validation, and success; retain current defaults for direct entry. Inline party creation already stays in the invoice and should remain unchanged.

**Risk:** medium: open redirects, selecting a newly archived record, duplicate submissions, and stale version handling. A redirect change must not change service execution or idempotency.

### UX-15 — P2: pagination offers endless empty pages; empty states vary [B/C]

**Files/routes:** `Views/Shared/_Pagination.cshtml`, `Views/Inventory/Index.cshtml`, `Views/Workers/Index.cshtml`, `Views/Payroll/Index.cshtml`, catalog Index views, controllers supplying 50-row pages, `ViewModels/Reports/ReportPageViewModel.cs`; paginated Index routes and `/Reports`.

**Current:** shared Next always exists. Inventory page 2 had no rows but offered page 3. Some tables/Payroll list have no useful empty explanation. Profitability and association pagination already handle the end correctly.

**Simpler:** final page → explicit end; no matches → scope/reset/create guidance appropriate to permissions.

**Minimal change:** supply HasNext via one extra read row (or reliable existing count) for affected lists/reports; retain filter/query state. Improve empty content without removing historical data.

**Risk:** medium for read-pagination plumbing; low for empty-state copy. Changing only “rows == 50” can still give an empty page on exactly 50 results. Verify zero/one/50/51 rows and reversal/report-summary row peculiarities.

### UX-16 — P2: field labels/errors are inconsistent [B/C/M]

**Files/routes:** `Views/Purchases/Create.cshtml`, `Views/Sales/Create.cshtml`, `Views/Sorting/Create.cshtml`, `Views/Production/Create.cshtml`, `Views/Reports/Index.cshtml`, `Views/Attendance/Day.cshtml`, `wwwroot/js/workflow.js`, `_ValidationScriptsPartial.cshtml`, `ViewModels/Finance/RecordPaymentViewModel.cs`, `ViewModels/Workers/CreatePayrollViewModel.cs`, `Controllers/FactoryController.cs`; affected form routes.

**Current:** visible labels for dynamic kg/price fields and ordinary report filters lack explicit associations; browser snapshot shows unnamed numeric/report controls. Most forms rely on one All summary; some DataAnnotations use default messages without Arabic ErrorMessage. Unobtrusive validation scripts are loaded on Login, not consistently on business forms; native constraints and service errors do exist.

**Simpler:** clear Arabic label/unit → nearby field/row error → summary linking to the failed control; submitted values retained.

**Minimal change:** unique label/id pairs, field error spans and summary focus; dynamic renumbering must also update error targets. Localize existing messages without relaxing bounds. Verify failed POST and dynamically added rows in a disposable environment before adopting a broad validation-script change.

**Risk:** medium: do not claim native/client checks replace service validation, duplicate handlers, lose fields on errors, or regenerate RequestKey/version tokens incorrectly. English server-message occurrence still needs runtime verification.

### UX-17 — P2: expense classification terminology interrupts routine entry [B/C]

**Files/routes:** `Views/Expenses/Create.cshtml`, `_TreatmentFields.cshtml`, `Review.cshtml`, `Views/Expenses/Details.cshtml`, `Services/ExpenseClassificationService.cs`; `/Expenses/Create`, `/Expenses/Review/{id}`.

**Current:** optional notes precede required description; category and accounting treatment are different choices with dense explanations. Direct treatment correctly needs already-included operation cost confirmation and stable reference.

**Simpler:** date/category/amount/description → explicit treatment with short approved examples → applicable operation/reference fields → save.

**Minimal change:** reorder existing controls, identify optional fields, add plain Arabic help and preserve progressive disclosure already implemented. Leave treatment unselected until consciously chosen.

**Risk:** medium/high if labels imply accounting advice. No category-to-treatment auto-mapping, default overhead allocation, capitalization, or “add cost again” action. Unimplemented authorized cost correction is an open product/accounting question, not a new UX workflow to invent.

### UX-18 — P2: association edits/reversals lose month/search context [C/M]

**Files/routes:** `Views/Associations/Index.cshtml`, `Edit.cshtml`, `EditInstallment.cshtml`, `Delete.cshtml`, `Views/FinancialCorrections/Reverse.cshtml`, `Controllers/AssociationsController.cs` Edit/EditInstallment/PayInstallment/ConfirmDelete/Restore; `/Associations?month=&q=&page=&focusId=`.

**Current:** payment keeps month/page/focus but drops q; edit redirects keep focus only; month-picker form drops search; reversal Back goes to generic Associations. The full-month summary intentionally differs from searched cards.

**Simpler:** scoped month/cards → edit/pay/correct → same month/search and focused association; clear distinction between full-month totals and card search.

**Minimal change:** propagate compatible local context, preserve explicit full-month summary copy, keep trash/restore paths and installment-level links.

**Risk:** medium: focus target may not match search or may be deleted; provide an explicit focused-record exception/reset notice, not disappearance. Preserve soft deletion, payments/history, payout turn semantics, and concurrency tokens.

### UX-19 — P3: labels and progress do not always describe the action [B/C]

**Files/routes:** `Views/Payroll/Index.cshtml`, `Views/Cheques/Index.cshtml`, `Views/WorkerAdvances/Index.cshtml`, `Views/Operations/Index.cshtml`, `Views/Sorting/Index.cshtml`, `Views/Production/Index.cshtml`, `Helpers/Labels.cs`; section Index/Create routes.

**Current:** generic “تسجيل جديد”/“حفظ”; “الطرف” search on internal operations; progress ribbon maps material stage to a conceptual step and has no current “منتج نهائي” step. It is not an event-by-event production history.

**Simpler:** explicit “تسجيل شيك”, “تسجيل سلفة”, “إنشاء مسودة أجور”, “رقم العملية”; ribbon labelled as current material stage with a trace-history link.

**Minimal change:** view copy and presentational state labels; preserve actual configurable stage names and statuses.

**Risk:** low: do not label history as completed events, or draft review as a harmless GET preview. Search copy must reflect actual query support rather than promise stage-name search that does not exist.

### UX-20 — P2: mobile tables hide decision columns horizontally [B/C/M]

**Files/routes:** `wwwroot/css/figma.css`, `Views/Inventory/Index.cshtml`, `Views/Shared/_DocumentList.cshtml`, `_ReportTable.cshtml`, `Views/Workers/Index.cshtml`, `Views/Payroll/Details.cshtml`; inventory/document/report/worker/payroll routes.

**Current:** tables retain a 560 px minimum width on small screens. At 390 px Inventory table container was 342 px with 593 px content; visible initial columns were batch/material/stage/source/date, while quantities required horizontal scrolling. This is contained scrolling, not confirmed whole-page overflow. Other tables need record-rich mobile verification.

**Simpler:** identify record plus most important quantity/balance/action immediately; access all remaining columns in the same table or expandable row.

**Minimal change:** per-table priority column order or an optional compact mobile row summary using the same data, with explicit access to full columns; add scroll guidance. Retain desktop table and print content/styles.

**Risk:** medium: don't hide any feature/column without accessible full-data alternative; don't duplicate form IDs or change values/precision to simplify layout. Test RTL horizontal scroll, touch, keyboard, and 320/390/768/desktop widths.

## 5. Proposed improved navigation structure

Keep the existing sidebar appearance and current routes. Add clearer section links and page labels; the hierarchy below is an information architecture, not a demand to fit every leaf into the sidebar simultaneously. Every listed destination must remain discoverable through its section landing/navigation on both mobile and desktop.

```text
الرئيسية /
الوارد والمشتريات /Purchases
  إضافة وارد /Purchases/Create; المستند → المورد → السداد → الدفعات
المخزون /Inventory                         [persistent Finance entry; existing Employee entry]
  الكميات حسب المادة /Reports?type=Inventory
  الدفعات والحركة /Inventory; تفاصيل ومصادر /Inventory/Details/{id}
  رصيد افتتاحي /Inventory/Opening           [Finance only]
التشغيل /Operations
  متابعة الدفعات /Operations
  الفرز /Sorting; تشغيل/تصنيع /Production
  إنشاء/متابعة/دمج عبر existing Create routes and selected batches
الصادر والمبيعات /Sales
  إضافة صادر /Sales/Create; المستند → العميل → التحصيل → مصادر المخزون
الحسابات /Accounts
  حسابات العملاء /Accounts
  حسابات الموردين /Accounts?tab=suppliers
  بيانات العملاء /Customers; بيانات الموردين /Suppliers
  تحصيل/سداد /Payments/Pay
  المصروفات /Expenses; الشيكات /Cheques; الجمعيات /Associations
  التصحيح من السجل المعني: cancellation/reversal/review/history
العمال /Workers
  حضور اليوم /Attendance/Day; سجل الحضور /Attendance; تسجيل فردي /Attendance/Create
  السلف /WorkerAdvances; أجور الأسبوع /Payroll; إنشاء مسودة /Payroll/Create
  بيانات العامل /Workers/Edit/{id?}; حسابه /Workers/Details/{id}
التقارير /Reports
  التشغيل والمخزون: Inventory, Purchase, Sale, Sorting, Production, Waste
  الحسابات: Expense, Balances, Cheque, Association
  العمال: Attendance, Advance, Payroll
  مقارنة أسعار شهرية /Reports?type=Prices
  الربحية /Reports/Profitability
    Material, Source, Monthly, Prices, Valuation, Expenses
الإعدادات والمزيد /More
  المواد /Items; مراحل التصنيع /ProductionStages; فئات المصروفات /ExpenseCategories
  Keep existing Reports/Inventory shortcuts as alternate access
```

Employee retains authenticated inventory access and no Finance quick actions/reports/costs. Owner/Admin see the same authorized operations as before. Do not add user administration, shipments, payout receipt, or other unimplemented feature destinations.

## 6. Proposed quick actions

Use the existing design's buttons/icons in a reusable Razor partial. A compact “إجراء جديد” menu can expose the complete list without requiring nine large header buttons. Home's existing five shortcuts should remain; attendance can gain a visible Home shortcut. Each action opens a real existing GET form/workbench; no cosmetic buttons.

| Label | Existing route | Context behavior |
|---|---|---|
| إضافة وارد | `/Purchases/Create` | Preserve invoice draft/inline supplier flow. |
| تشغيل دفعة | `/Operations` | Selected batch actions may go directly to existing Sorting/Production Create. |
| إضافة صادر | `/Sales/Create` | With item context, preselect item only and explain allocation. |
| تحصيل من عميل / دفع لمورد | `/Payments/Pay` | Party/invoice context when available; generic picker remains accessible. |
| تسجيل مصروف | `/Expenses/Create` | Explicit accounting treatment, no default or auto cost addition. |
| حضور اليوم | `/Attendance/Day` | Current date; historic dates remain selectable. |
| تسجيل سلفة | `/WorkerAdvances/Create` | `workerId` from account/list row when available. |
| تسجيل شيك | `/Cheques/Create` | Current route has no party-prefill parameter; add only form context later, not a false existing link contract. |
| إنشاء مسودة أجور | `/Payroll/Create` | Required week/workdays and attendance guidance; approval separate. |

Association create/installment pay and master-data actions remain contextual in their sections. Payroll approve/pay, cheque status, cancellations, reversals, and deletes must stay deliberate record-specific POST actions, not generic quick actions.

## 7. Recommended form improvements

| Form family | Minimal improvement | Mandatory behavior to preserve |
|---|---|---|
| Purchases/Sales | Explicit material choice for new lines; searchable options; associated kg/price labels; nearby errors; meaningful remove-last-row behavior (disabled with reason or documented reset). Preserve inline modal draft behavior. | `Lines[i]`, customer/supplier IDs, Paid, date, method, RequestKey, anti-forgery and single POST. Don't require an extra initial-payment transaction. |
| Sales allocations | Explain FIFO; matching-material batch choices and availability; visible selected manual allocation scope. | Optional manual allocations and current server date/stock checks. No automatic exact-batch sale from workbench. |
| Sorting/Production | Searchable batch/output options; clear stage/unit labels; preserve live mass feedback; reveal required waste reason; cost explanation near input. | Inputs/outputs/merge/waste paths, configurable stages, original costing rules, saved source-attribution disclaimers. Suggestions are not new restrictions. |
| Payments | Context header, party balance/document identity, explicit collect/pay button, consistent cancel; optional reference/notes remain accessible. | Party-wide and document-linked meanings; credits/overpayments governed by existing service; no invented cap. |
| Expenses/Review | Core fields before optional notes; brief treatment examples; existing direct-only fields and confirmation; explicit cancel. | No automatic classification, overhead policy, or double capitalization. Review preserves original record/history. |
| Attendance | Partial fraction opens on status choice; labels/errors attached to worker row; recorded/locked state links. | Status must be chosen; bulk action optional; atomic save, lock and correction rules unchanged. |
| Payroll | Week-specific attendance links and clear persisted-draft description; review links; explicit state/action distinction. | Seven-day period, selected WorkingDays, calculations/eligibility, overlapping-period validation, adjustments/reasons, separate approval/payment. |
| Advances/Cheques | Searchable worker/party selectors, meaningful save text, cancel; display party type/worker context. | Cheque cashing semantics, advance deduction rules, current server validation. |
| Associations | Preserve current installment modal and remaining/full/partial indicators; maintain month/query context in forms. | Payment totals, deleted/restored history, apply-to-unpaid option, version checks, turn not equated with receipt. |
| Master records/opening inventory | Explicit create/edit titles; back distinct from reload; optional notes disclosure; stage/code visible in item lists; explain opening balance vs new transaction. | Active/archive access, opening debt/stock semantics, historic costs, original row version and existing immutability. Do not remove the opening-inventory Stage field until binding/validation is deliberately reviewed. |

No required business field was identified as safely removable outright. Most opportunities are clearer grouping, optional-field disclosure, selection assistance, and contextual values. Opening balance, fractional attendance, accounting treatment, and transformation cost fields may appear technical but carry existing business meaning.

### General-report filter applicability from source

| Type | Applicable controls today | Important semantics |
|---|---|---|
| Inventory | itemId, q (material name) | Current balance; date controls do not reconstruct historical stock. |
| Purchase/Sorting/Production | from/to, partyId, itemId, q (document number) | Finalized documents; internal operations generally have no party. Item filter checks document output lines. |
| Sale | from/to, partyId, itemId, q (document number) | Existing matched-line revenue/COGS summary, not whole invoice if item scope selected. |
| Waste | from/to, partyId, q for operation rows | Waste-sale revenue row uses its own date query; do not imply every filter affects that summary. |
| Balances | partyId, q (name), to | Balance through end date; from is not used. |
| Expense | categoryId, q (description), from/to | Original and reversal events, current classification notices. |
| Attendance/Advance | workerId, from/to | q is not currently a name filter here. |
| Payroll | from/to | Filters payroll start dates. |
| Cheque | partyId, status, from/to | Due-date range; status currently applied after paging (UX-05). |
| Association | from/to | Due-date installments; overview name/month search is a separate surface. |
| Prices | itemId, from/to | Weighted monthly purchase/sale prices; not factory net profit. |

Make these limits explicit in copy and control visibility. If additional filtering is desired, scope it as a read-only query task; do not pretend the UI already supports it. Preserve access to all report types and documented summary semantics.

## 8. Recommended redirects and return behavior

All “current success” entries here are source-traced, not POST-tested.

| Operation | Current success/cancel | Recommended destination |
|---|---|---|
| Purchase/Sale Create | Own Details; cancel to own list | Keep Details. Add useful next-stage/account actions and retained list context. |
| Sorting/Production Create | Own Details; cancel `/Operations` | Keep Details for multi-output review; direct next actions per output. Cancel back to selected batch context. |
| Opening inventory | OpeningDetails | Keep; trace/next action and original Inventory scope link. |
| Payment Pay | Party Details; cancel `/Accounts` | Origin invoice/party/list when explicitly carried; preserve default ledger for generic entry. Include a ledger link either way. |
| Master Edit | Own master list | Origin account/list with query/page when carried; default master list otherwise. |
| Worker advance | Generic advance list | Worker account when initiated there; otherwise list with scope retained. |
| Expense Create/Review | Details (or list if no returned ID); Create footer cancel `/Accounts` | Keep Details/review audit trail; return/cancel to expense list or initiating context, consistently. |
| Daily attendance | Same date Day | Keep. Record correction currently returns to Edit to show history; retain dated-day and related-draft links. |
| Single attendance | Attendance Index | Keep history alternative; optionally return to originating dated day/worker context. |
| Payroll generation/approve/pay/adjust | Same Details | Keep; navigate among worker/day records without losing payroll context. |
| Cheque Create/ChangeStatus | Unfiltered first-page Index | Focus exact cheque and retain filters/page where valid; explicit notice if new state leaves a filtered result set. |
| Association Pay | Month/page/focus retained, q lost | Add q; existing focus scrolling is valuable. |
| Association edit/delete/restore | Index with limited/no context | Preserve month/q/page; allow safe focus exception or clear scope notice for deleted/nonmatching record. |
| Financial Reverse | Same preview; Back generic register | Keep evidence of success; add source detail/card/worker context and explicit replacement-entry link where permitted. |
| Login | Home regardless of ReturnUrl | Respect only an authorized local ReturnUrl; default remains role-appropriate Home/Inventory. Observed sign-in from inventory returned to Home. |

Do not use unrestricted browser history as the only cancel behavior. Do not navigate to a posted form URL after success. Return context is navigation state, not a new business field; preserve model bindings, tokens and existing fallback routes. Local validation prevents off-site redirects and preserves destination authorization.

## 9. Screen-by-screen improvement plan

| Screen / exact view family | Proposed UI work | References |
|---|---|---|
| Shared `_Layout`, `_Sidebar`, `_AccountsNav` | Consistent section links, persistent Inventory, compact quick actions, hierarchy/back labels, active tab handling. Retain existing visual tokens. | UX-01,07,13 |
| Home/Index | Keep five shortcuts and existing period metrics; add attendance access; do not conflate net party balance with Accounts gross positive debts. | UX-07 |
| Purchases/Index, Create, Details | Meaningful create label, label/error associations, preserve inline party modal; explicit output next actions and source-account links. | UX-08,16,19 |
| Sales/Index, Create, Details, `_SaleSources` | Explain stock/allocation, correct option scope, expose source record links, retain COGS and lineage evidence. | UX-02,06,16 |
| Operations/Index | Visible section links/stage anchors, direct next tasks, clarify page-scoped counts and alternative stages/materials. | UX-07,08,19 |
| Sorting and Production Index/Create/Details | Existing batch/stage preselection, selection search, explicit actions, linked input/output history, selected-batch Back. | UX-08,13,16,19 |
| Inventory/Index, Details | Retained material filter, visible scope/aggregate link, linked movement documents, source-root profitability entry, mobile quantity priority. | UX-01,06,10,15,20 |
| Inventory/Opening, OpeningDetails | Preserve opening-cost explanation and reversal blocks; clear selected material/stage and return scope. | UX-13,16 |
| Accounts/Index | Retain debt/row actions; explicit master-maintenance links and list context. | UX-03,07,14 |
| Customers/Suppliers Index/Edit/Details + `_PartyAccount` | Consistent master vs account labels, visible edit/back, recent payment history links, return context; retain complete ledger and archived access. | UX-03,12,13,14 |
| Payments/Pay | Context values, document identity, intentional change-party, explicit button, origin cancel/success. | UX-03,16 |
| Expenses Index/Create/Details/Review | Local search/filter access; form order/treatment help; linked review/reversal and contextual return. Keep financial semantics. | UX-09,12,13,17 |
| Cheques Index/Create/management partial | Unified row scope, report-to-management links, search/type labels, explicit state confirmation and focused return. | UX-05,13,16 |
| Associations Index/Create/Edit/EditInstallment/Delete/Trash | Preserve current overview/modal/cards; propagate month/query; retain accessible delete/restore/history and explicit turn meaning. | UX-18,13 |
| Workers Index/Edit/Details | Keep direct attendance/advance actions; fix recorded attendance links, contextual edits/advance returns, searchable names. | UX-11,13,14 |
| Attendance Index/Create/Day/Edit | Day vs history distinction, partial reveal, row errors, explicit dated-day Back, lock/draft links. | UX-11,13,16 |
| WorkerAdvances Index/Create | Local worker/date search/filter access, worker context/cancel, explicit save, existing reversal path. | UX-09,12,13,14 |
| Payroll Index/Create/Details | Meaningful empty state, attendance readiness links, linked worker review, explicit draft/approved/paid actions. | UX-04,06,13,15,19 |
| Reports Index/Profitability and `_ReportTable` | Applicability map, compatible filter retention, all 14+6 sections reachable, entity action links, sensible pagination and price distinctions. | UX-06,09,10,15,20 |
| More/Index; Items/ProductionStages/ExpenseCategories Index/Edit | Keep all existing destinations; show item stage/code; consistent back/create labels, searchable maintained catalogs, usable empty/end states. | UX-07,13,15,19 |
| Account/Login/Denied; Shared/Error | Local return context, readable permission/error recovery, existing Arabic login and request reference; no auth policy change. | UX-13,16; redirect table |

## 10. Small implementation tasks and acceptance criteria

**These are a proposed backlog, not authorization to implement during this audit.** Order starts with recoverable navigation/context work, then tightly scoped read-model work. S = a limited view/JS task; M = multiple views or a read-only controller/projection addition. No estimates in hours are asserted.

| Order / task | Priority / size / dependency | Exact scope | Acceptance criteria |
|---|---|---|---|
| T01 Retain inventory material scope | P1 / S / none | Inventory Index GET form, scope/reset display (UX-01) | From Home material link, search LOT retains itemId; only matching material remains; clear scope intentionally removes it; pagination preserves q/itemId. |
| T02 Contextual payment identity/cancel | P1 / M / none | Payments GET read context/view/local return state (UX-03) | Supplier Back preserves supplier tab/q/page; invoice-start form names document; party-wide flow still possible; failed validation retains fields/return state; off-site return rejected. No ledger rule change. |
| T03 Clarify automatic/manual sales allocation | P1 / M / none | Sale form + workflow option metadata (UX-02) | New blank line requires intentional material; valid preselected item remains; manual choices match line material; changed-material draft mismatch is visible; no allocation still invokes unchanged FIFO; two-line index binding works. |
| T04 Add report record links, one family at a time | P1 / M / none | ReportService link metadata and report partial (UX-06) | Purchase/production/sorting/payroll/cheque/party/association rows link to correct IDs; existing Sale/Expense/Attendance/Advance links remain; back retains filters. Inventory links use unambiguous material IDs. |
| T05 Payroll recovery links | P1 / S / none | Payroll Create/Details links/copy (UX-04) | Selected week links to dated attendance; worker names open accounts; create button describes persisted draft; approve/pay remain distinct; locked attendance stays read-only. |
| T06 Cheque report→management and focused return | P1 / M / T04 | Cheque/report links + existing action redirect context (UX-05) | Any filtered report record opens exact cheque even beyond page1; pending-only status controls; change returns to focus/filter with scope notice if needed; registration alone never changes debt. |
| T07 Correct cheque pagination filter order | P1 / M / T06 | Separate read-only Cheque query task (UX-05) | With >50 mixed statuses, status/date filters select before paging; no false-empty first page; management/report identify same scoped records. No status transition/accounting calculation change. |
| T08 Shared navigation and quick actions | P2 / M / T01 | Existing shared layout/sidebar/section partials (UX-07) | All routes in section5 discoverable; Inventory persistent; quick actions open real routes; Employee sees no Finance actions/costs; active supplier/report/worker states correct; mobile drawer works by keyboard/touch. |
| T09 Direct batch continuation links | P2 / M / none | Batch outputs/workbench action partial (UX-08) | Known mixed/sorted/crushed output reaches correct existing form in one action, batch prefilled; no suggestion falls back to explicit stage choice; merge/other stages/history/sale retained; depleted source has trace route. |
| T10 Mobile board stage navigation | P2 / S / T09 | Operations anchors/scroll guidance (UX-08) | At 390 px with first two stages empty, nonempty stages are immediately discoverable through visible anchors; all stages remain accessible; counts labelled page scope; no whole-page horizontal overflow. |
| T11 Report-specific filter presentation | P2 / M / none | Reports Index applicability/copy (UX-09) | Inventory has no implied worker/status/date history filter; each of 14 types exposes all actually supported filters; type switch explains resets; date meanings and summary scope remain accurate. |
| T12 Retain profitability context | P2 / S / none | Profitability section URLs and labelled report entries (UX-10) | Item-selected Material→Prices retains item/dates; Source/Monthly retain compatible root/supplier; Expenses clears incompatible entity filters visibly; Valuation drops customer; both Prices reports remain available. |
| T13 Contextual profitability links | P2 / M / T12 | Inventory/material/source context links (UX-10) | Purchase/opening root opens Source report; transformed batch offers its explicit root choices, never supplies intermediate ID as root; financial links Finance-only; no total recalculation. |
| T14 Partial attendance/recorded anchors | P2 / S / none | Day/status JS, Workers row links (UX-11) | Partial choice reveals fraction; full/absent keep normal meaning; all-present only runs on click; recorded worker reaches real correction/history; locked day remains view-only; save atomicity unchanged. |
| T15 Discover permitted correction actions | P2 / M / T04 | Party recent entries/history anchors and source Back (UX-12) | Recent payment opens matching history; document cancellation states payments are separate; reversal shows original and block reason; no unrestricted posted edit introduced; version/reason/confirmation fields preserved. |
| T16 Consistent form cancel/context | P2 / M / T02 | Form footer, master/advance/association navigation only (UX-13,14,18) | Every create/edit has correct cancel; direct entry uses stable fallback; association month/q/page retained; no new action hidden; reload-latest distinguished from cancel; invalid/changed data not silently discarded. |
| T17 Reliable pagination/empty states | P2 / M / none | Shared pager plus read-only HasNext inputs (UX-15) | Zero/1/50/51-result cases end correctly; empty search offers reset; filters preserved; association/profitability existing correct behavior retained; report summaries not miscounted as data rows. |
| T18 Field labels and Arabic error recovery | P2 / M / T03,T14 | Dynamic forms/report labels/ViewModel messages (UX-16) | Unique labels/IDs and errors for added rows; keyboard reaches failure; submitted values retained; server rejects the same invalid cases; all displayed messages Arabic; anti-forgery/RequestKey/version bindings unchanged. |
| T19 Expense form ordering/help | P2 / S / none | Expense Create/Treatment/Review copy (UX-17) | Required core fields precede optional notes; treatment remains deliberate; direct fields reveal correctly; operation limits/inclusion confirmation intact; examples approved against existing classification semantics. |
| T20 Clear action names and mobile data priorities | P2/P3 / M / T10,T17 | Labels and per-table summaries/order (UX-19,20) | Explicit create/save wording; material-stage ribbon not presented as completed history; at 390 px available kg/balance/action readable with record identity; every omitted initial column has full-table access; print retains all data. |
| T21 Role/RTL/browser regression pass | Verification / M / T01–T20 in implemented slices | Isolated development database; no UI framework change | Execute affected journey submissions and invalid cases, desktop/mobile navigation, console, roles and existing domain checks; compare records/totals before/after. Run only tests relevant to each implemented slice, then full release checks if justified. |

For T05, readiness **links** are the first task. A numeric readiness dashboard is optional follow-up only after verifying it can reuse the service's eligibility definitions; it must not become a second payroll engine.

### Implementation boundary and regression gate

Keep current Razor/Bootstrap/CSS/JS conventions, local Arabic font, RTL direction, visual tokens, anti-forgery, POST URLs, field names, version guards, and RequestKey behavior. Proposed controller changes are limited to read-only data for context/filtering/link identity and validated navigation destinations. No entity/schema/migration changes, valuation changes, accounting policy changes, production rules, or new frontend architecture are needed.

Relevant existing verification families for a future implementation: `FactoryFlowTests`, `CrossMonthFactoryTests`, `ProductionCostAllocationTests`, `SalesCogsTests`, `OpeningInventoryTests`, `ProfitabilityReportTests`, `FinancialIdempotencyTests`, `FinancialCorrectionTests`, `ExpenseClassificationTests`, `AssociationEditingTests`, `AssociationOverviewTests`, `PayrollCalculationTests`, `DailyAttendanceTests`, `AttendanceCorrectionTests`, and `MasterDataConcurrencyTests`. Avoid running DB-writing checks against the currently used factory database. A POST/browser fixture should use an explicit isolated development database and records.

### Remaining manual browser verification

| Area | Needed scenario | What is unverified now |
|---|---|---|
| Purchases/Sales | New/existing party, initial partial/full payment, invalid rows, multiple lines, manual vs automatic allocations | Server save/replay, stock/debt result, returned invalid form fields, dynamic validation errors. |
| Sorting/Production | Mixed/sorted/crushed batches, several outputs, merge, sellable/damaged waste, unavailable/date-invalid inputs | Sorting form path with available mixed stock, save/rollback, stage configuration fallbacks, subsequent batch continuation. |
| Finance | Invoice and party-wide payments, credits, cancelled records, expense reversal/review | POST validation/redirect execution, concurrent change handling, all blocked correction explanations. |
| Workers | Complete/incomplete week, partial days, advances already deducted, draft/approved/paid payroll | Draft generation, first missing-worker recovery, approval/pay/adjust, correction locks and history. |
| Cheques | >50 mixed-status/due-date records, focused older cheque, allowed/blocked transitions | False-empty pagination reproduction, state changes and ledger effects, filtered return. |
| Associations | Active/partial/overdue installments, multiple pages, nonmatching focused card, deleted/restored records | Payment modal/save, search/month/focus return, edit/delete/restore/reversal behavior and responsive record-rich cards. |
| Mobile | 320/390/768 widths for long forms, ledger, payroll, full reports and installment modal | Touch input/keyboard, RTL horizontal scroll ergonomics, print, large Arabic names, focus on error/confirmation. |
| Roles/session | Owner and Employee, stale session from deep link, denied destination | End-to-end permissions/return flow; Admin was the only browser role tested. |

### Expected daily impact and how to measure it

- Known batch → next-stage form can drop from two navigations to one. Two-stage continuation can save two navigations while retaining both saves and output reviews.
- A consistent direct attendance entry can remove the Workers landing step for daily attendance. Known-worker advance entry is already short; improve context rather than falsely promising fewer business inputs.
- Contextual report links can remove leaving a report, reopening a feature list, and repeating a search. Actual reduction depends on record location and current starting page.
- Inventory search and payment/profitability/association return retention prevent repeated selection and reduce scope errors. These are reliability improvements even where raw click count is unchanged.
- Better applicable filters, mobile quantity visibility, partial-day disclosure, and explicit accounting labels reduce interpretation effort; no measured error-rate improvement is claimed.

After implementation, replay the 16 journeys with the same start page, role, and disposable data. Record task completion, wrong-destination events, required clicks, scope retention, validation recovery, and mobile record discovery. Acceptance requires all existing features remain reachable and the original business tests still pass. This audit ends at the documented proposal.
