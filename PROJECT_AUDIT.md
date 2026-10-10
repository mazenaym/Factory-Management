# Plastic Factory Management — Read-only project audit

Audit date: **8 October 2026, Africa/Cairo**  
Workspace: `E:/Projects/inventory`  
Disposition: **Substantial MVP implementation; not verified as complete or ready for unrestricted business use. No fixes implemented.**

## 1. Scope, requirements and evidence

Reviewed the single .NET 10 MVC application: 25 controller files, 31 service files, 36 model files, 42 view-model files, 72 view files and five test files, together with startup, EF configuration/migrations, seed/provisioning, JavaScript, CSS and project documentation. Vendor libraries were not subjected to a separate dependency/security audit.

**The original signed-off requirements were not present.** [README.md](E:/Projects/inventory/README.md), [IMPLEMENTATION.md](E:/Projects/inventory/IMPLEMENTATION.md), [UI-CONSOLIDATION.md](E:/Projects/inventory/UI-CONSOLIDATION.md), [REFACTORING.md](E:/Projects/inventory/REFACTORING.md) and [VERIFICATION.md](E:/Projects/inventory/VERIFICATION.md) are the available baseline. They are implementation-authored descriptions, not independent proof of original requirements or successful operation. Requirements compliance beyond that baseline is **Cannot verify**. Do not interpret the extension list below as newly imposed requirements.

Documented decisions respected in this audit:

- One MVC project, direct EF Core use, shared normalized document/party tables, explicit feature controllers/services.
- KG stock, EGP money, Cairo business dates, proportional source attribution persisted at posting.
- Input/direct costs distributed by sellable output weight, including sellable waste; discarded waste receives no stock value.
- Pending cheques do not settle debt; cashing settles once.
- Immediate finalized material postings; cancellation retains records and reverses movements.
- Invoice-linked payments and on-account balances are deliberately distinct.
- Saving-association payout dates are informational. A cash/bank general ledger, taxes, measured lineage and all-discarded runs are not promised by the documented MVP.

Evidence labels used below:

- **R — reproduced now:** build or read-only HTTP result from this audit.
- **S — source evidence:** implementation/control-flow review; database scenario not executed now.
- **H — historical evidence:** existing test code plus the supplied execution log/manual acceptance notes. This is not a current pass.
- **U — unverified:** requires original requirements, authorized database writes, authenticated acceptance testing or deployment information.

“Complete and verified” is reserved for the narrowly exercised capability. A compiling service or historical passing scenario does not earn that classification for its whole module. No completion percentage is assigned: the authoritative denominator is unavailable.

## 2. Build, tests and read-only boundary

### Results from this audit

The workspace is **not a Git checkout**: `git status --short` returned `fatal: not a git repository (or any of the parent directories): .git`. Consequently there is no commit/diff baseline. SHA-256 hashes were captured for 319 existing files outside `bin`, `obj` and `.vs`; comparison before report creation found **0 changed files**.

Build/test commands ran against an unchanged temporary copy, excluding generated/workspace-cache directories, at:

`C:/Users/Home/AppData/Local/Temp/PlasticFactoryAudit_26e47e53f153458f962ead3188289329`

This avoids modifying the application's source, existing `bin`/`obj`, migrations or UI. Build products and restore intermediates exist only in the temporary copy; normal tool caches may be used. `PROJECT_AUDIT.md` is the sole intended workspace addition.

| Check | Exact command/result |
| --- | --- |
| SDK | `dotnet --info`: SDK **10.0.300**, MSBuild **18.6.3+caa81fa49**, host/ASP.NET runtime **10.0.8**, Windows **10.0.26300**, `win-x64`; no `global.json`. |
| Build | `dotnet build 'C:/Users/Home/AppData/Local/Temp/PlasticFactoryAudit_26e47e53f153458f962ead3188289329/PlasticFactoryManagement.csproj' --nologo` — exit **0**, **0 warnings**, **0 errors**, elapsed **00:00:08.23**; restore succeeded. |
| Conventional tests | `dotnet test 'C:/Users/Home/AppData/Local/Temp/PlasticFactoryAudit_26e47e53f153458f962ead3188289329/PlasticFactoryManagement.csproj' --no-build --no-restore --nologo --verbosity normal` — exit **0**, MSBuild “Build succeeded”, **0 warnings**, **0 errors**, elapsed **00:00:00.41**. **No test suite executed and no test-case result summary was emitted. This is not a business-test pass.** |
| Actual custom tests | **Not run.** [FactoryFlowTests.Run](E:/Projects/inventory/Tests/Integration/FactoryFlowTests.cs:12) replaces the catalog with `PlasticFactory_Test_<GUID>`, calls `MigrateAsync`, inserts/updates business data and finally calls `EnsureDeletedAsync`. Running `--self-test` would create/migrate/drop a database, which exceeds this audit's strict no-schema/no-database-write interpretation. No existing application database was opened for business testing. |
| Prior test result | [test-results.log](E:/Projects/inventory/test-results.log) ends with **“77 checks passed.”** [VERIFICATION.md](E:/Projects/inventory/VERIFICATION.md) also reports 77 integration checks and earlier browser scenarios. Both are **historical evidence only**, without a Git revision tying them to this snapshot. |
| Migration status | Three migration source files are present; the two follow-ups add expense notes and association deletion flags. **Applied database version, pending model changes and upgrade behavior were not verified now.** No migration/seed/provisioning command was run. |

### Read-only HTTP smoke checks

Started the temporary build with:

```text
dotnet C:/Users/Home/AppData/Local/Temp/PlasticFactoryAudit_26e47e53f153458f962ead3188289329/bin/Debug/net10.0/PlasticFactoryManagement.dll --urls http://127.0.0.1:5187 --environment Development
```

Using an HTTP client with redirects disabled:

| Request | Observed result |
| --- | --- |
| `GET /Account/Login` | **200**, `text/html; charset=utf-8`; contains `dir="rtl"` and an antiforgery token field. |
| `GET /Inventory` | **302** to `/Account/Login?ReturnUrl=%2FInventory`. |
| `GET /Purchases` | **302** to `/Account/Login?ReturnUrl=%2FPurchases`. |
| `GET /Reports` | **302** to `/Account/Login?ReturnUrl=%2FReports`. |
| `GET /css/site.css` | **302** to login instead of CSS. |
| `GET /lib/bootstrap/dist/css/bootstrap.min.css` | **302** to login instead of CSS. |
| `GET /js/site.js` | **302** to login instead of JavaScript. |
| `POST /Account/Login` without token or credentials | **400**; rejected by antiforgery before the sign-in action. |

The temporary server was stopped afterward. No successful login, seed, posting or business database mutation was performed. Authenticated Admin/Owner/Employee behavior, mobile layout, printing, keyboard interaction and full workflows were reviewed in source, **not re-executed visually**. SQL availability/permissions were not tested; the custom-suite limitation is the read-only boundary, not a demonstrated SQL failure.

## 3. Feature completion matrix

Classification applies to the described feature, not merely the existence of a route. Issue IDs link the matrix to the detailed findings below.

| Feature | Classification | Implementation and verification evidence |
| --- | --- | --- |
| Original requirements compliance | **Cannot verify** | No independent requirements artifact; current README used as provisional baseline. |
| Single-project structure and compilation | **Complete and verified** | .NET 10 MVC project and Razor compilation pass now (R); maintainability improvements remain, I24. |
| Anonymous login page and protected-route challenge | **Complete and verified** | Narrow HTTP checks above pass (R); successful authentication/role matrix remains U. |
| Login styling/scripts | **Implemented but needs improvement** | Static resources challenge anonymous callers (R), I10. |
| Admin/Owner finance and Employee inventory restrictions | **Cannot verify** | Finance policies and Razor cost guards exist (S); full authenticated HTTP/security matrix absent, T01. |
| User provisioning | **Implemented but needs improvement** | Identity CLI exists; automatically migrates before validating input, I22. No account-management UI. |
| Item catalog and archiving | **Implemented but needs improvement** | `ItemService.Save`, unique code, stage-change guard after transactions (S); stale edits/validation gaps, I07/I19. |
| Supplier/customer setup and inline creation | **Implemented but needs improvement** | Separate services/endpoints, opening ledger entry, invoice modal (S/H); stale edits and archive/settlement conflict, I07/I16. |
| Purchase invoices, source batches and initial payment | **Implemented but needs improvement** | `PurchaseService.Create`, transactional source batch/origin/debt/payment (S/H); replay contract and correction limits, I12/I17. |
| Sorting with multiple inputs/outputs | **Implemented but needs improvement** | Common transformation engine enforces mass balance and persists input/output relationships (S/H); no current SQL run, validation edge cases I19. |
| Configurable production operations | **Implemented but needs improvement** | Active named stages, arbitrary input/output selection (S/H); next-stage suggestion is name-based, UX06. |
| Discarded/sellable waste and direct manufacturing cost | **Implemented but needs improvement** | Explicit waste/reason and weight-based cost allocation (S/H); full-loss runs intentionally absent, missing-feature table; end-to-end yield ambiguity I18. |
| Current batch quantities and partial consumption | **Implemented but needs improvement** | Transactional cached balances and signed movements, shortage/date guards (S/H); current DB accuracy not verified; historical handling I11. |
| Persisted proportional lineage and sale source shares | **Implemented but needs improvement** | `BatchLineage`, `BatchOrigin`, `SalesTraceabilityService.Sources` (S/H); intermediate-batch forward view incomplete, I09. |
| FIFO/manual sale allocation and initial receipt | **Implemented but needs improvement** | Saved allocation quantity/cost; explicit availability/material/date validation (S/H); failed FIFO submission mutates form, I13. |
| Purchase/sale/operation cancellation | **Implemented but needs improvement** | Reversal entries, preserves original records, blocks downstream movement (S/H); historical period inconsistency I11, no partial returns I17. |
| Customer/supplier balances and payment cancellation | **Implemented but needs improvement** | Signed ledger, on-account payments/credits, non-cheque reversal (S/H); settlement attribution/archive limits I16/I17. |
| Pending cheque tracking and cashing once | **Implemented but needs improvement** | State guard and payment link (S/H); listing/filter defects I06/I08; post-cashing dishonour absent I17. |
| Worker setup | **Implemented but needs improvement** | Wage/overtime/start/active fields (S); current active flag controls historical payroll eligibility, I02; stale edits I07. |
| Individual/daily attendance | **Implemented but needs improvement** | Duplicate prevention, roster atomicity, finalized-period lock (S/H); no correction workflow and precision gap I04/I19. |
| Weekly wage/absence/overtime calculation | **Partially implemented** | Regular full-week scenario represented in tests (H); joiners/leavers I02, rate evidence I14. |
| Payroll draft/finalize/paid lifecycle | **Partially implemented** | Expected-state actions and advance reservations (S/H); unrecoverable competing drafts I03 and correction gap I04. |
| Worker advances and carry-forward | **Implemented but needs improvement** | Remaining advance calculation and FIFO deduction (S/H); replay can duplicate advances, I01; no correction/refund flow I17. |
| Expense categories and cash/bank expenses | **Partially implemented** | Categorized expense, notes, optional document reference (S/H); replay I01, cancellation absent I17, no capitalization reconciliation I20. |
| Association installment generation/partial payment | **Implemented but needs improvement** | Monthly clamp/overpayment guard/summary (S/H); partial-payment replay I01. |
| Association edit/delete/restore | **Implemented but needs improvement** | Rowversion preview guards and recoverable deletion (S/H); mutable metadata/payout-display ambiguity I21; audit-history gap I14. |
| Actual association payout receipt | **Missing** | Payout turn/date only; explicitly informational in README. Scope-dependent extension M01. |
| Dashboard and due alerts | **Implemented but needs improvement** | Period/current figures and obligations (S/H); aggregate yield and payroll-state interpretation I18. |
| Inventory summary report | **Implemented but needs improvement** | Current quantity/cost report groups by name instead of item identity, I05. |
| Purchase/sale/sorting/production reports | **Implemented but needs improvement** | Date/finalized/party/output-item filtering (S); inconsistent applicable filters and cancellation periods I08/I11. |
| Waste/revenue report | **Partially implemented** | Waste quantities plus revenue row (S); selected item and revenue party/query filters not honored, I08. |
| Party balance report | **Implemented but needs improvement** | Ledger summed through end date (S); clearly an as-of balance, not period turnover; no current reconciliation test. |
| Attendance/advance/expense reports | **Implemented but needs improvement** | Relevant worker/category/date filters exist (S); unstable tie ordering/paging and paid-vs-current semantics require tests. |
| Payroll report | **Partially implemented** | Whole payroll net totals (S); worker filter ignored, I08; draft totals included I18. |
| Cheque report | **Partially implemented** | Due-date/party filters (S); status filtered after paging, I06. |
| Association report | **Implemented but needs improvement** | Due installments and all payments (S/H); active-obligation view, not immutable cash history. |
| Weighted monthly prices | **Implemented but needs improvement** | Quantity-weighted prices; one historical assertion (H); lower date bound and party filter semantics I08, unbounded materialization I23. |
| Arabic RTL and responsive daily workflow | **Implemented but needs improvement** | RTL document, Arabic labels, responsive CSS, consolidated screens (S/H); login assets R failure; full browser QA U, UX section. |
| Validation, antiforgery and form binding | **Implemented but needs improvement** | Global antiforgery; missing-token rejection R; service checks S; adjustment binding and boundary gaps I15/I19. |
| Transactions and write concurrency | **Implemented but needs improvement** | Serializable transaction plus SQL application lock and rowversions (S/H); edit-page stale state I07 and lock scope/performance I23. |
| Audit/reconciliation controls | **Partially implemented** | Creator/updater timestamps, reversal records and persisted allocations; no general change journal, cost reconciliation test missing I14/T03. |
| Automated regression execution | **Partially implemented** | Custom five-file suite; `dotnet test` executes none (R), SQL runner not rerun, I25. |
| Production deployment/data correctness | **Cannot verify** | No production configuration, applied-schema inspection, restore drill, operational reconciliation or load test performed. |

## 4. Critical business logic issues and detailed findings

**No Critical-severity defect was substantiated in this read-only audit.** The High findings below can duplicate financial entries, block payroll or misstate reports. They should be addressed before treating the application as business-complete. Unless marked R, the failure mechanism is established by source review; the described scenario is a regression test to run later, not a claim of a new database reproduction.

### I01 — Financial writes lack consistent replay protection

**Feature / priority / status:** Expenses, advances and association payments — **High; Implemented but needs improvement** (S).

**Current implementation and paths:** [ExpenseService.Create](E:/Projects/inventory/Services/ExpenseService.cs:7), [WorkerAdvanceService.Create](E:/Projects/inventory/Services/WorkerAdvanceService.cs:7), [AssociationService.Create / PayInstallment](E:/Projects/inventory/Services/AssociationService.cs:7). `CreateExpenseViewModel`, `CreateAdvanceViewModel` and `CreateAssociationViewModel` declare request keys, but the services/entities do not persist/check them and their views do not submit them. Association payment takes only installment ID, amount and date. The JavaScript button-disable in [associations.js](E:/Projects/inventory/wwwroot/js/associations.js) is not server replay protection.

**Problem/impact:** Double submission or a network retry creates a second expense/advance/association. Replaying a 40 payment against a 100 installment creates two payments totaling 80, because both independently fit the remaining balance. Serialization prevents simultaneous races, not repeated valid financial effects. Worker debt and reported spending can be overstated.

**Recommended change:** Persist a unique operation key for each financial write, enforce same-key/same-payload replay semantics and return the original outcome. Cover sequential and concurrent retries; retain the remaining-balance check.

### I02 — Midweek starters can block everyone's payroll; leavers can disappear

**Feature / priority / status:** Payroll eligibility — **High; Partially implemented** (S).

**Current implementation and paths:** [PayrollService.Generate](E:/Projects/inventory/Services/PayrollService.cs:9) selects currently active workers with `StartDate <= end`, then requires exactly the same `workingDays` attendance count for each. [AttendanceService.AddValidated](E:/Projects/inventory/Services/AttendanceService.cs:30) prohibits dates before employment. [WorkerService.Save](E:/Projects/inventory/Services/WorkerService.cs:7) permits changing current start date and active status.

**Problem/impact:** In a six-day week, a worker starting near the end cannot legitimately have six attendance days; their inclusion rejects the entire payroll. A worker archived before payroll generation is excluded even if they worked during the period. No end date or effective employment history exists.

**Recommended change:** Define scheduled days and employment eligibility per worker/period, prorate under an approved rule and retain employment-effective dates. Test starters, leavers, rehiring and historical payroll after archival. Do not solve this by fabricating pre-employment attendance.

### I03 — Multiple payroll drafts can reserve the same advances and strand a draft

**Feature / priority / status:** Payroll draft recovery — **High; Partially implemented** (S).

**Current implementation and paths:** [PayrollService.Generate / ChangeState / Adjust](E:/Projects/inventory/Services/PayrollService.cs:9), [PayrollController](E:/Projects/inventory/Controllers/PayrollController.cs), [PayrollStatus](E:/Projects/inventory/Models/Common/Enums/PayrollStatus.cs).

**Problem/impact:** Two non-overlapping weekly drafts generated before either finalizes can each snapshot the same outstanding advance. Finalizing one consumes it; finalizing the second fails `remaining == 0`. `Adjust` changes only adjustment/net, not the saved advance deduction. There is no draft discard/recalculate path, and overlap checks prevent replacement. A legitimate later payroll becomes stuck without database intervention or an incorrect compensating advance.

**Recommended change:** Define draft reservation/chronological-finalization rules, provide explicit recalculation/review and safe draft cancellation, and validate current advance state before finalization. Keep finalized amounts immutable. Test two drafts, reverse finalization order and new advances after draft creation.

### I04 — Routine attendance/payroll mistakes have no controlled recovery path

**Feature / priority / status:** Attendance and payroll corrections — **High; Partially implemented** (S).

**Current implementation and paths:** [AttendanceService.Create / CreateDay / AddValidated](E:/Projects/inventory/Services/AttendanceService.cs), [AttendanceController](E:/Projects/inventory/Controllers/AttendanceController.cs), [PayrollService](E:/Projects/inventory/Services/PayrollService.cs), [Views/Attendance/Day.cshtml](E:/Projects/inventory/Views/Attendance/Day.cshtml).

**Problem/impact:** Attendance is append-only even before payroll finalization. An incorrectly marked absence cannot be corrected. An extra recorded day can make `days.Count == workingDays` fail. Payroll drafts cannot be discarded or regenerated; changing a wage after draft creation does not refresh it. Manual money adjustments can patch net pay but leave the attendance evidence incorrect.

**Recommended change:** Add audited pre-finalization corrections and draft recalculation/discard with review. For finalized records, define adjustment/reversal documents instead of destructive edits. Preserve intentional finalize/paid separation.

### I05 — Inventory report merges different materials sharing a name

**Feature / priority / status:** Inventory reporting — **High; Implemented but needs improvement** (S).

**Current implementation and paths:** [ReportService.Get, Inventory case](E:/Projects/inventory/Services/ReportService.cs:45) uses `GroupBy(x => x.Item.Name)`. [ItemService.Save](E:/Projects/inventory/Services/ItemService.cs) and [ApplicationDbContext.OnModelCreating](E:/Projects/inventory/Data/ApplicationDbContext.cs) require unique item codes, not names.

**Problem/impact:** Distinct codes/stages with the same display name collapse into one quantity and weighted cost. This is particularly plausible when operators reuse a plastic name for different stages. Batch stock may remain correct while the management report is wrong.

**Recommended change:** Group by immutable item ID and expose code/stage alongside name. Test two items with identical names, distinct quantities/costs and item-filtered/unfiltered reports.

### I06 — Cheque status filtering occurs after pagination

**Feature / priority / status:** Cheque obligations report — **High; Partially implemented** (S).

**Current implementation and paths:** [ReportService.Get, Cheque case](E:/Projects/inventory/Services/ReportService.cs:77) retrieves 50 records then evaluates status inside `foreach`. [ChequesController.Index](E:/Projects/inventory/Controllers/ChequesController.cs) separately loads a management list ordered by ID without the report's date filters.

**Problem/impact:** With 50 earlier nonmatching cheques and matching pending cheques later, the first filtered page says there are no matching rows. The actionable cards and report can also show different populations/order on the same page. Operators may miss commitments or act on the wrong filtered set.

**Recommended change:** Parse/validate status and apply every predicate before `Skip/Take`; use deterministic tie ordering, counts and the same query for action/report views. Test more than 50 mixed-status rows.

### I07 — Rowversion does not protect most edit forms from stale overwrites

**Feature / priority / status:** Catalog, party and worker editing — **High; Implemented but needs improvement** (S).

**Current implementation and paths:** [AuditedEntity.Version](E:/Projects/inventory/Models/Common/AuditedEntity.cs), [WorkerService.Save](E:/Projects/inventory/Services/WorkerService.cs), [ItemService.Save](E:/Projects/inventory/Services/ItemService.cs), [SupplierService.Save](E:/Projects/inventory/Services/SupplierService.cs), [CustomerService.Save](E:/Projects/inventory/Services/CustomerService.cs), [ProductionStageService.Save](E:/Projects/inventory/Services/ProductionStageService.cs), [ExpenseCategoryService.Save](E:/Projects/inventory/Services/ExpenseCategoryService.cs); their edit view models have no original version. Association edits are the positive counterexample.

**Problem/impact:** Each POST reloads the latest entity inside the lock and applies the old form values. SQL rowversion sees the freshly loaded version, so the second browser silently overwrites the first browser's saved wage, archive status or catalog data. The global lock does not span user think-time.

**Recommended change:** Round-trip the original version and reject or explicitly resolve stale forms, following the association pattern. Add a two-browser wage-edit test and auditable change history.

### I08 — Reports accept filters that do not constrain their results

**Feature / priority / status:** Reporting contract — **High; Partially implemented** (S).

**Current implementation and paths:** [ReportService.Get](E:/Projects/inventory/Services/ReportService.cs:10), [ReportsController.Index](E:/Projects/inventory/Controllers/ReportsController.cs), [Views/Reports/Index.cshtml](E:/Projects/inventory/Views/Reports/Index.cshtml).

**Problem/impact:** Waste ignores `itemId`; its revenue query also ignores selected party/search although operation rows use the shared document predicates. Payroll ignores `workerId`. Prices ignores `partyId` and loads all lines through the end date; a midmonth `from` includes earlier days of that month in the displayed averages. Manufacturing item selection checks output lines only, not inputs. Every filter is shown for every report, including irrelevant ones. Users can reasonably mistake unfiltered totals for requested figures.

**Recommended change:** Define a per-report filter contract, expose only applicable fields and apply them to all rows/totals. If prices intentionally use whole calendar months, use month controls and label that behavior. Make input/output item semantics explicit. Test each filter independently and combined, including summary rows.

### I09 — Forward tracing stops short for intermediate production batches

**Feature / priority / status:** Batch traceability — **Medium; Implemented but needs improvement** (S).

**Current implementation and paths:** [InventoryController.Details](E:/Projects/inventory/Controllers/InventoryController.cs:23), [Views/Inventory/Details.cshtml](E:/Projects/inventory/Views/Inventory/Details.cshtml), [MaterialTransformationService.Create](E:/Projects/inventory/Services/MaterialTransformationService.cs).

**Problem/impact:** `BatchOrigin.SourceBatchId` always identifies original purchase batches. Descendant/sales queries using `SourceBatchId == id` work for purchase roots but not an intermediate crushed/sorted batch. Immediate child links exist, so manual traversal is possible; a consolidated view of all downstream sales from an intermediate batch is absent. Investigation requires multiple pages and can miss later branches.

**Recommended change:** Traverse persisted parent-child lineage for arbitrary batch descendants, with clear direct/root-attribution labels and cancellation status. Do not reinterpret origin weights as measured physical tracking. Test an intermediate batch split through two later stages and multiple sales.

### I10 — Anonymous login cannot load its styles or scripts

**Feature / priority / status:** Login UX/static assets — **Medium; Implemented but needs improvement** (**R**).

**Current implementation and paths:** [Program.cs](E:/Projects/inventory/Program.cs:13), especially fallback authentication and `MapStaticAssets` at line 49; [Views/Shared/_Layout.cshtml](E:/Projects/inventory/Views/Shared/_Layout.cshtml).

**Problem/impact:** The login HTML permits anonymous access, but static endpoints inherit the authenticated fallback policy. Three actual resource requests returned 302 to login. A fresh visitor gets missing styling/JavaScript; cached assets can conceal the defect in manual acceptance testing.

**Recommended change:** Deliberately allow anonymous access to public static assets while retaining authorization on business routes. Add fresh-session HTTP checks for CSS/JS content type and status; verify the actual rendered resource URLs too.

### I11 — Cancellation rewrites past operational totals without matching period semantics

**Feature / priority / status:** Historical reporting and reversals — **High; Implemented but needs improvement** (S).

**Current implementation and paths:** [CancellationService.Cancel](E:/Projects/inventory/Services/CancellationService.cs:9), [LedgerService.CancelPayment](E:/Projects/inventory/Services/LedgerService.cs:42), [ReportService.Get](E:/Projects/inventory/Services/ReportService.cs), [DashboardService.Dashboard](E:/Projects/inventory/Services/DashboardService.cs), [InventoryTransaction](E:/Projects/inventory/Models/Inventory/InventoryTransaction.cs).

**Problem/impact:** Cancelling a prior-period invoice excludes it from all operational reports because they test its current status. Its debt reversal is dated today, so a ledger balance as of the earlier period still includes the original debt while that period's invoice report no longer includes the invoice. Stock reversal uses the original document reference/date; there is no separate business-effective movement date. Cancelled payments similarly disappear from original-period collection metrics. This is the documented current-status behavior, but it cannot serve as stable closed-period reporting.

**Recommended change:** Agree whether reports are current-state or as-of accounting reports and label them accordingly. For stable periods, persist cancellation/effective dates, report original and reversal flows in their periods and define backdating/period locks. Add cross-month cancellation and reconciliation tests. Current stock reporting should remain clearly labeled current.

### I12 — Request-key replay does not validate operation or payload

**Feature / priority / status:** Invoice/payment idempotency — **Medium; Implemented but needs improvement** (S).

**Current implementation and paths:** [PurchaseService.Create](E:/Projects/inventory/Services/PurchaseService.cs:9), [SalesService.Create](E:/Projects/inventory/Services/SalesService.cs:9), [MaterialTransformationService.Create](E:/Projects/inventory/Services/MaterialTransformationService.cs:9), [LedgerService.Pay](E:/Projects/inventory/Services/LedgerService.cs:33).

**Problem/impact:** An existing key returns the old ID without checking kind, party, date or submitted amounts. Reusing an earlier key with changed form data reports success but does not save the change; reusing a key across material workflows can return an ID that the destination details action refuses. This is not an authorization bypass; it is a misleading success/replay contract.

**Recommended change:** Store/compare a normalized payload fingerprint and operation type; reject conflicting key reuse, validate nonempty keys, and test same versus changed payload and cross-kind replay.

### I13 — Failed FIFO sale submission changes the operator's input into manual allocations

**Feature / priority / status:** Sale retry UX — **Medium; Implemented but needs improvement** (S).

**Current implementation and paths:** [SalesService.Create](E:/Projects/inventory/Services/SalesService.cs:9) appends FIFO decisions directly to `l.Allocations`; [SalesController.Create POST](E:/Projects/inventory/Controllers/SalesController.cs) returns the same model after failure; [Views/Sales/Create.cshtml](E:/Projects/inventory/Views/Sales/Create.cshtml) renders those allocations as manual selections.

**Problem/impact:** A later-line shortage or invalid initial payment rolls back the database but leaves earlier automatically allocated rows in the input object. The retry now follows the manual branch. Editing quantity or changing stock between attempts can produce allocation-total/availability failures until the operator removes unexpected rows.

**Recommended change:** Calculate FIFO into local posting data without mutating submitted input. Preserve the user's explicit allocation mode and test a multi-line rollback followed by correction/resubmission.

### I14 — Payroll snapshots and mutable-record audit evidence are incomplete

**Feature / priority / status:** Financial auditability — **Medium; Partially implemented** (S).

**Current implementation and paths:** [PayrollService.Generate](E:/Projects/inventory/Services/PayrollService.cs:9), [PayrollLine](E:/Projects/inventory/Models/Workers/PayrollLine.cs), [ApplicationDbContext.SaveChangesAsync](E:/Projects/inventory/Data/ApplicationDbContext.cs), [AuditedEntity](E:/Projects/inventory/Models/Common/AuditedEntity.cs), [AssociationService.Edit / EditInstallment](E:/Projects/inventory/Services/AssociationService.cs).

**Problem/impact:** Payroll saves base wage and overtime amount, but not the overtime rate, overtime hours or explicit attendance snapshot that produced it. README's statement that overtime rates are snapshotted is stronger than the stored model. Creator/latest-updater fields do not preserve before/after history of wages, installment amount/date edits or repeated adjustments. Historical totals survive, but explaining a dispute can be difficult.

**Recommended change:** Preserve the relevant rate/hours/attendance evidence for finalized payroll and introduce an append-only reasoned change journal for material administrative/financial edits. Test reconstruction after changing worker rates and association terms.

### I15 — Payroll adjustment ignores model-binding failure

**Feature / priority / status:** Financial input validation — **Medium; Implemented but needs improvement** (S).

**Current implementation and paths:** [PayrollController.Adjust](E:/Projects/inventory/Controllers/PayrollController.cs:48), [PayrollService.Adjust](E:/Projects/inventory/Services/PayrollService.cs:39).

**Problem/impact:** The controller does not check `ModelState.IsValid` before posting primitive parameters. An invalid decimal can bind as zero with a ModelState error; with a valid reason and draft line the service can accept zero and overwrite an existing adjustment. Browser number controls do not protect direct/malformed requests.

**Recommended change:** Use a validated command model, reject invalid ModelState and derive the redirect payroll ID from the actual line. Test malformed, missing and overflowing decimals through HTTP, not just service calls.

### I16 — Archiving a party prevents settlement of existing obligations

**Feature / priority / status:** Party lifecycle and payments — **Medium; Implemented but needs improvement** (S).

**Current implementation and paths:** [SupplierService.Save](E:/Projects/inventory/Services/SupplierService.cs), [CustomerService.Save](E:/Projects/inventory/Services/CustomerService.cs), [LedgerService.Record](E:/Projects/inventory/Services/LedgerService.cs:9), [ChequeService.ChangeStatus](E:/Projects/inventory/Services/ChequeService.cs:15), [PaymentsController.Pay](E:/Projects/inventory/Controllers/PaymentsController.cs).

**Problem/impact:** Parties may be archived with balances or pending cheques; settlement then requires `IsActive`. Cashing an existing cheque fails after archival because it calls `Record`. The user must reactivate the party to clear old obligations.

**Recommended change:** Distinguish permission for new trading from settlement of existing debt, or block archival with an explicit obligations explanation. Test archived-party collection/payment/cheque settlement.

### I17 — Several posted financial events lack reversal or settlement completion

**Feature / priority / status:** Financial exception workflows — **High; Partially implemented** (S; some extensions require scope confirmation).

**Current implementation and paths:** [ExpenseService](E:/Projects/inventory/Services/ExpenseService.cs), [WorkerAdvanceService](E:/Projects/inventory/Services/WorkerAdvanceService.cs), [AssociationService.PayInstallment](E:/Projects/inventory/Services/AssociationService.cs:125), [ChequeService.ChangeStatus](E:/Projects/inventory/Services/ChequeService.cs:15), [LedgerService.Record / CancelPayment](E:/Projects/inventory/Services/LedgerService.cs), [CancellationService.Cancel](E:/Projects/inventory/Services/CancellationService.cs).

**Problem/impact:** Ordinary payments can be cancelled, but expenses, advances and association payments have no corresponding correction/reversal flow. Deleting an association hides its payment history from active totals without reversing cash; the UI correctly warns of this. A cashed cheque can never become dishonoured/reversed through an authorized workflow. On-account receipts cannot later be allocated to invoices, and cashing a cheque creates only an on-account payment. Credits can therefore coexist with invoices showing unpaid balances. Full invoice cancellation is not a partial return/refund flow.

**Recommended change:** First add controlled, reasoned corrections for supported posted events. Separately obtain business decisions for bounced-after-cashing cheques, cash refunds, partial returns and reallocating existing payments; never create a second receipt just to close an invoice. Test ledger/stock effects and immutable original history.

### I18 — Aggregate yield and payroll metrics can be misinterpreted

**Feature / priority / status:** Dashboard calculations — **Medium; Implemented but needs improvement** (S).

**Current implementation and paths:** [DashboardService.Dashboard](E:/Projects/inventory/Services/DashboardService.cs), [Views/Home/Index.cshtml](E:/Projects/inventory/Views/Home/Index.cshtml), [ReportService.Get, Payroll case](E:/Projects/inventory/Services/ReportService.cs:72).

**Problem/impact:** Yield sums inputs and good outputs across every sorting/manufacturing stage. For 100 → 90 → 81 KG it shows 171/190 = 90%, not the end-to-end yield of 81%. It is a weighted operation yield, not a factory material recovery ratio. Payroll-period totals include draft, finalized and paid amounts; they do not represent cash paid. Remaining advances are current balances inside a panel titled period details.

**Recommended change:** Label weighted operation yield explicitly; add chain yield only if needed. Separate draft/accrued/paid payroll indicators and label current advances. Test a multistage chain and all payroll states.

### I19 — Boundary validation is inconsistent with storage and dates

**Feature / priority / status:** Validation robustness — **Medium; Implemented but needs improvement** (S).

**Current implementation and paths:** [AttendanceService.AddValidated](E:/Projects/inventory/Services/AttendanceService.cs:30), [ApplicationDbContext.OnModelCreating](E:/Projects/inventory/Data/ApplicationDbContext.cs), [MaterialValidation.Line](E:/Projects/inventory/Services/MaterialValidation.cs), [MaterialTransformationService.Create](E:/Projects/inventory/Services/MaterialTransformationService.cs), [AssociationService.Create](E:/Projects/inventory/Services/AssociationService.cs:7), [EditProductionStageViewModel](E:/Projects/inventory/ViewModels/Catalog/EditProductionStageViewModel.cs), [ProductionStage](E:/Projects/inventory/Models/Catalog/ProductionStage.cs), [FactoryController.Attempt](E:/Projects/inventory/Controllers/FactoryController.cs).

**Problem/impact:** Attendance accepts day fractions/overtime with more than the database's three decimals; a positive tiny partial fraction can persist rounded to zero. Stage names permit 160 characters in the input model but only 100 in storage. Large allowed weight×price products can exceed `decimal(18,6)` inventory cost capacity; transformation cost/KG lacks an upper bound. Extreme date arithmetic (`AddMonths`/`AddDays`) is not consistently guarded. Some failures become generic database errors or uncaught range exceptions rather than actionable validation.

**Recommended change:** Align precision, maximum products, text lengths and date ranges across input/service/storage layers. Validate whole-document bounds and reasonable collection sizes before posting; add edge-value tests. Define backdating/future-entry rules with the business rather than guessing them.

### I20 — Expense linkage is informational, not landed-cost or cash reconciliation

**Feature / priority / status:** Manufacturing/expense costing — **Medium; Partially implemented** (S; scope-dependent extension).

**Current implementation and paths:** [ExpenseService.Create](E:/Projects/inventory/Services/ExpenseService.cs:7), [MaterialTransformationService.Create](E:/Projects/inventory/Services/MaterialTransformationService.cs), [Views/Expenses/Create.cshtml](E:/Projects/inventory/Views/Expenses/Create.cshtml).

**Problem/impact:** A linked expense does not change a purchase/output batch's cost. Direct operation cost is capitalized but has no corresponding cash/liability transaction. The form warns against entering it twice, yet no structured link reconciles a real payment to the capitalized amount. If users expect transport/electricity/payroll linkage to automatically capitalize costs or reconcile cash, that behavior is absent. The documented MVP only promises manually entered direct costs, so this is not proof of violating an original requirement.

**Recommended change:** Make the distinction explicit in the UI and agree capitalization rules. If required, support a linked allocation/payment mechanism that counts a cost once and reconciles it to its source. Keep overhead expenses separate from inventory costs.

### I21 — Association payout month can diverge from edited installment schedule

**Feature / priority / status:** Association schedule clarity — **Medium; Implemented but needs improvement** (S).

**Current implementation and paths:** [AssociationService.Edit / EditInstallment](E:/Projects/inventory/Services/AssociationService.cs:40), [Views/Associations/Index.cshtml](E:/Projects/inventory/Views/Associations/Index.cshtml) (`ownMonth` calculation and round tiles).

**Problem/impact:** The card computes payout month from association `Start + PayoutTurn - 1`, while individual installment due dates can move independently and association edits can preserve existing installment dates. The highlighted payout round can show one due month while the card announces another. Deleting that round still leaves a payout-month label. Whether contribution and payout schedules are independent is unspecified.

**Recommended change:** Establish a single explicit payout-date rule or label contribution due date and independently configured payout date separately. Test moved/deleted payout rounds and metadata-only schedule edits. Do not label any of them as money received.

### I22 — User provisioning can migrate the database before validating the request

**Feature / priority / status:** Deployment/provisioning — **Medium; Implemented but needs improvement** (S).

**Current implementation and paths:** [UserSetup.Create](E:/Projects/inventory/Data/Seed/UserSetup.cs:10) calls `MigrateAsync` at line 14 before validating credentials/role or checking for an existing user; [Program.cs](E:/Projects/inventory/Program.cs) exposes `--create-user`.

**Problem/impact:** A command understood as account provisioning can alter schema even when credentials are missing or the user already exists. The later “no change was made” message is broader than what the routine guarantees. Normal web startup itself does not migrate, which is good.

**Recommended change:** Separate deployment migrations from account creation; validate before side effects and document permissions. Ensure failed role assignment has a recoverable, explicit outcome. This routine was not executed during the audit.

### I23 — Read paths and the global write lock need volume validation

**Feature / priority / status:** Scale and responsiveness — **Medium; Implemented but needs improvement** (S).

**Current implementation and paths:** [PostingService.Atomic](E:/Projects/inventory/Services/PostingService.cs), [SalesTraceabilityService.Sources](E:/Projects/inventory/Services/SalesTraceabilityService.cs), [ReportService.Get, Prices](E:/Projects/inventory/Services/ReportService.cs:92), [SuppliersController.Details](E:/Projects/inventory/Controllers/SuppliersController.cs), [CustomersController.Details](E:/Projects/inventory/Controllers/CustomersController.cs), [SalesController.Choices](E:/Projects/inventory/Controllers/SalesController.cs), [ProductionController.Choices](E:/Projects/inventory/Controllers/ProductionController.cs), [AssociationReadService.Overview](E:/Projects/inventory/Services/AssociationReadService.cs), [AssociationsController.Trash](E:/Projects/inventory/Controllers/AssociationsController.cs).

**Problem/impact:** Price reporting materializes historical lines before grouping/paging; party accounts and trash load full histories; form selects load every available batch; sale source tracing issues a query per allocation; association cards load all rounds/payments. All writes share a 15-second global application-lock timeout, with no measured volume budget. This is a reasonable small-factory correctness strategy, not evidence of a current performance failure, but growth can produce slow screens/timeouts.

**Recommended change:** Measure realistic volumes; use paginated account history, server-search selectors, projected/aggregated queries and batched source retrieval. Preserve the existing lock until concurrency tests justify narrowing it. Add useful lock/failure telemetry before tuning.

### I24 — Structure is appropriate, but presentation duplication and weak diagnostics raise maintenance cost

**Feature / priority / status:** Code organization — **Low; Implemented but needs improvement** (S).

**Current implementation and paths:** [PlasticFactoryManagement.csproj](E:/Projects/inventory/PlasticFactoryManagement.csproj), [FactoryController.Attempt](E:/Projects/inventory/Controllers/FactoryController.cs), [Views/Sorting/Create.cshtml](E:/Projects/inventory/Views/Sorting/Create.cshtml), [Views/Production/Create.cshtml](E:/Projects/inventory/Views/Production/Create.cshtml), [Views/Associations/_AssociationManagement.cshtml](E:/Projects/inventory/Views/Associations/_AssociationManagement.cshtml), [Views/Home/Privacy.cshtml](E:/Projects/inventory/Views/Home/Privacy.cshtml).

**Problem/impact:** Domain folders and cohesive posting services are sensible. However, large one-line Razor/CSS fragments, dynamic `ViewBag` contracts, duplicated transformation forms and unused old partial/template remnants make review harder. Searches found no current reference to `_AssociationManagement` or an action for `Privacy`. `Attempt` swallows caught persistence exceptions into generic messages without application-level contextual logging. Tests compile into the application assembly by design.

**Recommended change:** Keep the simple architecture; format views, extract shared presentation components with typed models, remove unused remnants after reference verification, and log safe contextual diagnostics. Do not add repository/CQRS layers merely for appearance or merge distinct business posting services to reduce page count.

### I25 — Test success is easy to misread; coverage assertions are narrower than documentation

**Feature / priority / status:** Verification pipeline — **High; Partially implemented** (R/S/H).

**Current implementation and paths:** [scripts/test.ps1](E:/Projects/inventory/scripts/test.ps1), [FactoryFlowTests.Run](E:/Projects/inventory/Tests/Integration/FactoryFlowTests.cs:12), [PayrollCalculationTests.Run](E:/Projects/inventory/Tests/Payroll/PayrollCalculationTests.cs), [DailyAttendanceTests.Run](E:/Projects/inventory/Tests/Payroll/DailyAttendanceTests.cs), [AssociationOverviewTests.Run](E:/Projects/inventory/Tests/Finance/AssociationOverviewTests.cs), [AssociationEditingTests.Run](E:/Projects/inventory/Tests/Finance/AssociationEditingTests.cs), [PlasticFactoryManagement.csproj](E:/Projects/inventory/PlasticFactoryManagement.csproj).

**Problem/impact:** `dotnet test` returns success without business tests. The custom runner is fail-fast and shared-fixture based; “77” includes per-batch reconciliation assertions, not 77 independent isolated scenarios. Final reconciliation compares `AvailableKg` to movement quantities but never compares `RemainingCost` to movement costs. Migration runs before the `try/finally`, so a migration failure can leave a temporary database. There is no checked-in HTTP/browser test harness or coverage measurement.

**Recommended change:** Make the actual test command an explicit CI gate with machine-readable results; add isolated scenarios and cost/ledger invariants. A separate test project is optional if the one-project constraint remains. Put database creation/migration within protected cleanup and guard test connection/catalog selection. Correct verification claims to match actual assertions.

## 5. UX complexity and consolidation opportunities

These are source-based workflow observations, not fresh mobile usability results. Preserve backend functionality, traceability and explicit financial confirmation while reducing routine navigation.

| ID / priority | Current implementation and exact location | Problem / business impact | Recommended change |
| --- | --- | --- | --- |
| UX01 / Medium | [Accounts.Index](E:/Projects/inventory/Views/Accounts/Index.cshtml), [Suppliers.Index](E:/Projects/inventory/Views/Suppliers/Index.cshtml), [Customers.Index](E:/Projects/inventory/Views/Customers/Index.cshtml); corresponding controller `Index` actions | Account hub and standalone directories offer overlapping search/list/detail entry points; hub omits active status/direct editing while older pages retain it. | Make the hub the primary directory with active/archive filtering and edit actions; retain old URLs as compatible entry points. |
| UX02 / Medium | [Attendance.Day](E:/Projects/inventory/Views/Attendance/Day.cshtml), [Attendance.Create](E:/Projects/inventory/Views/Attendance/Create.cshtml), [Attendance.Index](E:/Projects/inventory/Views/Attendance/Index.cshtml); `AttendanceController.Day/Create` | Workers leads to the roster, but attendance history's “new” opens the single-worker form. Two different default entry flows increase confusion. | Use the roster as the default; keep a single-worker drawer for exceptions and controlled correction after I04. |
| UX03 / Medium | [Operations.Index](E:/Projects/inventory/Views/Operations/Index.cshtml), [_BatchOutputs](E:/Projects/inventory/Views/Shared/_BatchOutputs.cshtml), [Sorting.Create](E:/Projects/inventory/Views/Sorting/Create.cshtml), [Production.Create](E:/Projects/inventory/Views/Production/Create.cshtml) | From a posted operation, continuing a child requires child “follow” → workbench → next action → next form. Each stage repeats this navigation. | Offer “next operation on this output” alongside workbench/trace links, or embed the stage form in the focused workbench. Keep merge/split and operation-specific posting intact. |
| UX04 / Medium | [Payments.Pay](E:/Projects/inventory/Views/Payments/Pay.cshtml), [_PartyAccount](E:/Projects/inventory/Views/Shared/_PartyAccount.cshtml), [Sales.Details](E:/Projects/inventory/Views/Sales/Details.cshtml), [Purchases.Details](E:/Projects/inventory/Views/Purchases/Details.cshtml); `PaymentsController.Pay` | Invoice payment redirects to the party account, losing invoice context. On-account credits versus invoice remaining can require opening multiple screens. | Add contextual payment drawer/return destination and show account balance plus linked invoice balance together. Explain credit allocation until I17 is implemented. |
| UX05 / Medium | [Cheques.Index](E:/Projects/inventory/Views/Cheques/Index.cshtml), [_ChequeManagement](E:/Projects/inventory/Views/Cheques/_ChequeManagement.cshtml), `ChequesController.Index` | Two cheque representations on one page, with different sort/filter behavior. | One filtered actionable table/list; expandable details and status action on the same row. Preserve report/print mode. |
| UX06 / Medium | [WorkbenchReadService.Batches](E:/Projects/inventory/Services/WorkbenchReadService.cs), [Operations.Index](E:/Projects/inventory/Views/Operations/Index.cshtml) | Journey text hardcodes crusher/granulator while stage suggestion searches Arabic name substrings. Renamed/custom stages lose the suggestion; the journey is not actual history. | Configure stage display/order/next suggestions explicitly, retaining unrestricted alternate operations. Keep the existing warning that stage display is not full history. |
| UX07 / Medium | [Reports.Index](E:/Projects/inventory/Views/Reports/Index.cshtml), [ReportService.Get](E:/Projects/inventory/Services/ReportService.cs) | All filters appear at once; several are ignored. Text-only result cells require leaving reports to find documents. Print button prints the current paginated DOM, not a full report. | Show applicable filters, useful document links, explicit current/as-of labels and “current page” print wording; provide a full filtered export/print path if approved. |
| UX08 / Medium | [_Pagination](E:/Projects/inventory/Views/Shared/_Pagination.cshtml), [Operations.Index](E:/Projects/inventory/Views/Operations/Index.cshtml), [AssociationsController.Index/Edit/PayInstallment](E:/Projects/inventory/Controllers/AssociationsController.cs) | Generic pagination always shows Next, even after the last page. Workbench links drop selected batch/search context; association edits/payment redirects do not preserve all month/search/page context. | Use total/has-next information and preserve relevant context in action/return links. Avoid empty-page navigation. |
| UX09 / Medium | [Sales.Create](E:/Projects/inventory/Views/Sales/Create.cshtml), [workflow.js](E:/Projects/inventory/wwwroot/js/workflow.js), `SalesController.Choices` | Manual allocations list every available batch for every material; operator can select the wrong material/date and discover it only after posting fails. | Filter eligible batches per line/date, show allocation total/remaining quantity and preserve errors without converting FIFO to manual (I13). |
| UX10 / Medium | [Associations.Index](E:/Projects/inventory/Views/Associations/Index.cshtml), [AssociationReadService.Overview](E:/Projects/inventory/Services/AssociationReadService.cs) | Up to 12 cards × 120 rounds plus payment histories create a long page despite card pagination. Round edit/delete always navigates away. | Default cards to current/next/overdue rounds with expandable full schedule; use accessible inline edit/dialogs where appropriate. Keep explicit deletion preview and stale-version checks. |
| UX11 / Low | [Views/Shared/_Layout.cshtml](E:/Projects/inventory/Views/Shared/_Layout.cshtml), [wwwroot/css/site.css](E:/Projects/inventory/wwwroot/css/site.css), [Views/Reports/Index.cshtml](E:/Projects/inventory/Views/Reports/Index.cshtml), [Views/Payroll/Details.cshtml](E:/Projects/inventory/Views/Payroll/Details.cshtml) | RTL uses `dir=rtl` plus custom patches over LTR Bootstrap. Several plain labels lack `for`/IDs; generated defaults/errors are not consistently localized. No skip link. These are accessibility risks, not proven full-page overflow. | Verify keyboard/Arabic number entry/zoom/screen-reader and fresh-session mobile behavior. Use logical CSS/RTL-compatible components, associated labels, localized validation and a skip link. |
| UX12 / Low | [_AssociationManagement](E:/Projects/inventory/Views/Associations/_AssociationManagement.cshtml), [Home/Privacy](E:/Projects/inventory/Views/Home/Privacy.cshtml), duplicated purchase/sale and sorting/production forms | Unreferenced remnants add maintenance noise; similar forms can drift. Distinct purchase/sale actions themselves are useful and intentional. | Remove only confirmed unused presentation remnants; share form components without removing business-specific routes, validation or reports. |

Already useful: seven primary navigation areas; purchase/sale inline party creation; initial payment in the invoice; focused batch workbench; bulk attendance; association payment modal; optional disclosure of detailed lineage. Preserve these gains. Separate payroll review, finalization and paid confirmation are meaningful controls, not automatically “unnecessary steps.”

## 6. Missing features and scope decisions

All rows below classify the named capability as **Missing**. “Documented extension” means the README explicitly limits the MVP; absence alone is not a requirements failure. Priorities are proposed business-review priorities, not authorization to implement.

| ID / priority | Missing capability and current behavior | Evidence / business impact | Recommended decision/change |
| --- | --- | --- | --- |
| M01 / Medium | Actual association payout receipt; only payout turn/month exists. | [SavingAssociation](E:/Projects/inventory/Models/Associations/SavingAssociation.cs), [AssociationService](E:/Projects/inventory/Services/AssociationService.cs): no received amount/date/reference. Cannot reconcile payout receipt. | Documented informational scope; add receipt/reversal only if required. |
| M02 / Medium | Cash/bank accounts, opening cash, transfers and unified cashflow/general ledger. | [LedgerService.Record](E:/Projects/inventory/Services/LedgerService.cs), [Expense](E:/Projects/inventory/Models/Finance/Expense.cs), [PayrollService.MarkPaid](E:/Projects/inventory/Services/PayrollService.cs:50): party ledger, standalone expenses and status changes do not form a cash book. | Documented extension; agree cash-account/reconciliation scope before design. |
| M03 / High | Controlled expense/advance/association-payment correction; draft payroll recovery. | Services/actions in I03/I04/I17 contain no reverse/discard methods; mistakes remain operationally stuck. | Prioritize safe recovery of already supported workflows, retaining original evidence. |
| M04 / Medium | Partial customer/supplier returns, refunds, post-cashing cheque dishonour and on-account allocation. | [DocumentKind](E:/Projects/inventory/Models/Common/Enums/DocumentKind.cs), [ChequeStatus](E:/Projects/inventory/Models/Common/Enums/ChequeStatus.cs), [LedgerService](E:/Projects/inventory/Services/LedgerService.cs); only whole cancellation/standard payments. | Confirm original requirements; define reversal/credit documents and allocation ledger if needed. |
| M05 / Medium | Opening physical inventory, authorized stocktake adjustment and all-discarded production. | [InventoryService](E:/Projects/inventory/Services/InventoryService.cs) receives through documents; [MaterialTransformationService.Create](E:/Projects/inventory/Services/MaterialTransformationService.cs) requires positive output lines. No stock-adjustment module. | Documented all-discarded extension; agree startup-stock/stocktake scope. Avoid fake purchases or fake sellable output as workarounds. |
| M06 / Medium | As-of stock valuation and period closing. | Current batch balances in [ReportService.Get](E:/Projects/inventory/Services/ReportService.cs:45); no movement business date/close control, I11. | Confirm need for historical accounting; add effective-dated movement/reversal reporting if required. |
| M07 / Medium | Sale gross margin/profit report using saved allocation cost. | [SalesBatchAllocation.Cost](E:/Projects/inventory/Models/Sales/SalesBatchAllocation.cs) exists; [ReportService.Get](E:/Projects/inventory/Services/ReportService.cs) has no margin report. Price difference is not manufacturing profit. | Confirm reporting requirement; use actual saved COGS, not monthly price spread. |
| M08 / Low | Full filtered export/import and comprehensive printable statements. | [Views/Reports/Index.cshtml](E:/Projects/inventory/Views/Reports/Index.cshtml) offers browser print of paged rows; no export/import actions. | Documented extension; agree formats, pagination and reconciliation safeguards. |
| M09 / Medium | User administration/password recovery UI and fine-grained posting/cancellation roles. | [AccountController](E:/Projects/inventory/Controllers/AccountController.cs), [Program.cs](E:/Projects/inventory/Program.cs), [UserSetup.Create](E:/Projects/inventory/Data/Seed/UserSetup.cs); only login/logout and broad Finance policy. | Documented account-UI extension; current Employee read-only policy is intentional. Confirm whether operators need posting access before changing it. |
| M10 / Low | Enforced recipes, machine capacity, stage routing, measured/manual source attribution, units/currencies/tax engine. | [MaterialTransformationService](E:/Projects/inventory/Services/MaterialTransformationService.cs), [MaterialStage](E:/Projects/inventory/Models/Common/Enums/MaterialStage.cs), README assumptions. | Unconfirmed/out-of-scope extensions; do not mark the existing flexible weight-based workflow defective merely because these are absent. |

## 7. Testing gaps

### What the checked-in suite actually covers

The custom runner exercises service/EF integration directly: purchase stock/debt, two-source sorting, output/waste balance rejection, partial processing, multilevel origin attribution, FIFO/manual sales, shortage rollback, sale-source history after later consumption, expense-note persistence, payments, cash-once/pending-return cheques, association month-end and partial payments, normal weekly payroll, roster rollback/replay/finalization locks, two competing sales, purchase-key replay, sale reversal, cancellation dependency guards, one weighted-price example, selected dashboard/account/workbench figures, and association edit/delete/restore rules. Final assertions reconcile **stock quantity only** for each fixture batch.

That is meaningful coverage. It does **not** exercise MVC authorization/model binding/antiforgery, JavaScript, browser flows, production configuration or all business edge cases. Some documentation claims (payroll rate snapshots, cost reconciliation, broad cancellation/replay coverage) are stronger than the assertions found.

### Required regression/acceptance additions

| ID / priority | Scenario and expected evidence | Primary locations |
| --- | --- | --- |
| T01 / High | HTTP role matrix for anonymous, Employee, Owner, Admin on every GET/POST; financial fields absent in Employee HTML; CSRF and malformed binding; fresh login asset loading. | [Program.cs](E:/Projects/inventory/Program.cs), [Controllers](E:/Projects/inventory/Controllers), [Views/Inventory](E:/Projects/inventory/Views/Inventory), I10/I15. |
| T02 / High | Sequential/concurrent retries for every money-changing action; same-key changed-payload/cross-kind rejection; partial association payment replay. | [Tests/Integration/FactoryFlowTests.cs](E:/Projects/inventory/Tests/Integration/FactoryFlowTests.cs), I01/I12. |
| T03 / High | For every batch, reconcile quantity **and cost** to movement sums after partial/final consumption and reversals; reconcile allocation costs, all origin/lineage sums and party-ledger totals. | [InventoryService](E:/Projects/inventory/Services/InventoryService.cs), [MaterialTransformationService](E:/Projects/inventory/Services/MaterialTransformationService.cs), [CancellationService](E:/Projects/inventory/Services/CancellationService.cs). |
| T04 / High | Joiners/leavers/rehiring/archived workers, zero wage, changing rates, missing/extra attendance, partial-day rounding, advance greater than earnings and carry-forward, positive/negative adjustments. | [Tests/Payroll/PayrollCalculationTests.cs](E:/Projects/inventory/Tests/Payroll/PayrollCalculationTests.cs), I02/I04/I14/I19. |
| T05 / High | Two payroll drafts sharing advances, reverse finalization order, new advances after draft creation, repeated MarkPaid, paid/finalized correction rules. | [PayrollService](E:/Projects/inventory/Services/PayrollService.cs), I03. |
| T06 / High | Every report's applicable filters and summaries; identical material names; >50 mixed-status cheques; deterministic page boundaries; midmonth prices; invalid type/date/page values. | [ReportService](E:/Projects/inventory/Services/ReportService.cs), I05/I06/I08. |
| T07 / High | Unconsumed purchase reversal, transformation reversal, paid invoice cancellation/credit retention, payment reversal, multi-period report reconciliation and subsequent reposting. | [CancellationService](E:/Projects/inventory/Services/CancellationService.cs), [LedgerService](E:/Projects/inventory/Services/LedgerService.cs), I11/I17. |
| T08 / High | Stale edit forms for wages/items/parties; sale versus production versus cancellation concurrency; lock timeout/rollback and fresh independent contexts. | [PostingService](E:/Projects/inventory/Services/PostingService.cs), I07. Existing concurrency coverage is only two competing sales. |
| T09 / Medium | Manual allocation wrong material/future batch/duplicate batch/quantity mismatch; multi-line same-material sale; failed FIFO post corrected and resubmitted. | [SalesService](E:/Projects/inventory/Services/SalesService.cs), [workflow.js](E:/Projects/inventory/wwwroot/js/workflow.js), I13. |
| T10 / Medium | Multiple good output splits, unequal/very small weights, repeated fractional operations, last-consumption cost residual, all-waste rejection and inactive input/output materials. | [MaterialTransformationService](E:/Projects/inventory/Services/MaterialTransformationService.cs), [Rules.Allocate](E:/Projects/inventory/Services/Rules.cs). |
| T11 / Medium | Intermediate-batch downstream branches/sales and canceled descendants, versus purchase-root proportional shares. | [InventoryController.Details](E:/Projects/inventory/Controllers/InventoryController.cs:23), I09. |
| T12 / Medium | Archived-party payment/cashing, duplicate cheque identification, all pending transitions, future issue dates, post-cashing correction policy and invoice attribution. | [ChequeService](E:/Projects/inventory/Services/ChequeService.cs), [LedgerService](E:/Projects/inventory/Services/LedgerService.cs). |
| T13 / Medium | Association creation retries, schedule shortening/re-expansion/restoration boundaries, moved/deleted payout round, future-dated payments and large-card pagination. | [Tests/Finance](E:/Projects/inventory/Tests/Finance), I21. |
| T14 / Medium | Browser tests for dynamic rows/renumbering, inline party modal preserving invoice, large searchable lists, no-JS failure behavior, Arabic decimal entry, keyboard, mobile/zoom and print pagination. | [wwwroot/js](E:/Projects/inventory/wwwroot/js), [Views](E:/Projects/inventory/Views). Historical screenshots are not automated acceptance coverage. |
| T15 / Medium | Upgrade from each existing migration on a copy with real-shaped history; compare before/after balances/lineage; model drift and cleanup if migration fails. | [Data/Migrations](E:/Projects/inventory/Data/Migrations), [FactoryFlowTests.Run](E:/Projects/inventory/Tests/Integration/FactoryFlowTests.cs:12). |
| T16 / Medium | Realistic data volumes, response/query counts, write-lock contention, backup restoration and deployed Identity/key/session behavior. | [WorkbenchReadService](E:/Projects/inventory/Services/WorkbenchReadService.cs), [AssociationReadService](E:/Projects/inventory/Services/AssociationReadService.cs), I23. |

No line/branch coverage percentage can be honestly reported. The suite embeds fixed October 2026 dates and uses the real business clock for cheque settlement; introduce a controllable clock before treating it as portable across execution dates. The runner's direct service calls also bypass view-model attributes, so service and HTTP validation need separate assertions.

## 8. Prioritized improvement roadmap

This is a proposal for approval, not implementation work.

| Order | Scope | Acceptance gate |
| --- | --- | --- |
| 0 — Confirm baseline and verification boundary | Obtain original business requirements/accepted exclusions; decide whether disposable test-database writes are permitted for the next verification phase. Establish a version-control baseline and reconcile documentation to code. | Approved feature scope; known source revision; custom suite can be executed safely and reported separately from `dotnet test`. |
| 1 — Financial integrity and payroll operability | I01–I04, I07, I15, supported-event reversals in I17. | No duplicate money event on replay; starters/leavers paid correctly; competing drafts recoverable; attendance errors correctable; stale wage edits rejected; malformed requests never post. Run T02/T04/T05/T08. |
| 2 — Trustworthy reporting and access entry | I05/I06/I08/I10/I11/I18; clarify credit/invoice balances and inactive-party settlement. | Reports honor filter contracts across pages; duplicate names remain separate; as-of/current semantics reconcile; anonymous assets load; authenticated role tests pass. |
| 3 — Traceability, validation and evidence | I09/I12–I14/I19/I21/I22/I25. | Quantity/cost/ledger invariants pass; arbitrary-batch tracing works; retries preserve user intent; payroll inputs reconstructible; bounds/provisioning safe; actual CI gate produces test results. |
| 4 — Workflow consolidation and scale | UX01–UX12, I23/I24, targeted full-browser acceptance. | Fewer measured screen transitions, preserved context, accessible RTL behavior and usable print output; realistic-volume tests meet agreed targets; all backend capabilities remain reachable. |
| 5 — Approved business extensions only | Select M01–M10 based on original requirements and operational need: payout receipts, cash book, returns, stocktakes, historical valuation, profitability, exports or richer roles. | Each extension has explicit accounting/material invariants and acceptance scenarios before implementation. |

**Review conclusion:** The purchase → sorting → manufacturing → batch sale chain is implemented with meaningful safeguards and historical test evidence. It is not merely a collection of empty CRUD screens. However, fresh database verification is unavailable under the requested boundary, and identified retry, payroll lifecycle and reporting defects prevent a “complete and verified” assessment of the application as a whole. No source, schema, migration or UI fixes were made. Await user review and approval before implementation.

## 9. Planning addendum — confirmed costing requirements (8 October 2026)

This addendum records newly confirmed scope, not a re-execution of this audit or implementation of its recommendations. The six confirmed factory requirements and detailed acceptance/test contracts are in [IMPLEMENTATION.md](IMPLEMENTATION.md), TASK-044–TASK-049. Opening quantities and historical costs are known; input batch weights are known before mixing; batches and partial finished-goods sales cross months; both direct and general expenses exist; actual profitability is required. Accordingly, opening inventory and profitability are confirmed roadmap needs, superseding their earlier treatment as unconfirmed extensions in section 6.

The original audit above remains dated evidence. Source reviewed for this planning revision includes later financial replay/correction and attendance work; earlier counts, migration lists and issue statuses must not be presented as the current state without re-verification. Current reuse includes batch cost balances, proportional partial cost consumption, multi-input production, persisted sale allocation costs, expense corrections and the existing SQL test runner. Expense document linkage still does not establish capitalization or prevent double counting with production direct-cost fields; monthly price spread still does not establish profit.

The earlier “documented decisions” about proportional source attribution and sellable-waste cost describe existing code behavior only. **General overhead allocation policy, sellable waste valuation and mixed-batch output attribution remain unresolved for the new costing requirements. No default has been selected.** Known input weights do not by themselves establish per-output source attribution. Cutover, late-cost/cancellation periods and profit/variance definitions also need explicit agreement. Existing behavior is unchanged.

Revised order: **TASK-044 opening historical stock and TASK-045 expense classification → TASK-046 production allocation → TASK-047 COGS → TASK-048 profitability/price variance → TASK-049 final cross-month regression gate**. Test design begins alongside the first tasks and tests accompany each implementation step. TASK-044 is gated by cutover decisions; TASK-045 by expense treatment; TASK-046 by all three unresolved accounting policies; TASK-047 by approved carried costs and period corrections; TASK-048 by those decisions plus reporting definitions; TASK-049 cannot pass policy-dependent scenarios until approved expected results and implementations exist. See the roadmap decision/dependency tables for the exact gates and migration risks.

Only planning/documentation was updated. No application behavior, C# source, Razor views, entities, migrations or database content was changed, and no new verification pass is claimed. All six tasks await explicit implementation instruction.

## 10. TASK-044 implementation addendum (8 October 2026)

Following the user's subsequent explicit instruction, TASK-044 is now implemented. The earlier planning-only statement describes section 9's revision, not this later implementation. Admin/Owner have a dedicated opening inventory workflow under Inventory, with historical cost, effective date, separate OPN/OBL records, stock-ledger receipts, opening roots and controlled unused-stock reversal. No purchase invoice, supplier debt, payment or expense is created. Opening roots are usable through sorting/production/sales without requiring a historical supplier.

Current verification: `dotnet build` passed with zero warnings/errors; the actual `scripts/test.ps1` runner passed **465 checks**; a separate real MVC/SQL harness passed **31 HTTP checks** including role authorization, binding, CSRF, replay, sales and reversals. Both GUID-named disposable databases were removed. No application database was modified. EF confirmed no pending model changes; no TASK-044 migration is required. Full evidence, changed files, limitations and manual steps are in [docs/TASK-044.md](docs/TASK-044.md).

TASK-045–TASK-049 remain planned. General overhead, sellable waste valuation and mixed-batch output attribution remain unresolved; TASK-044 accepts supplied historical cost and reuses current processing behavior without selecting future accounting defaults. Implementation stops after TASK-044.

## 11. TASK-046 implementation addendum (8 October 2026)

Following the user's subsequent TASK-046 instruction, the carried-material plus manually entered new-direct-cost production flow is verified across differently priced purchase/opening batches, partial consumption, sorting/crushing/granulation, alternative configured stages, discarded/sellable waste, residual rounding, concurrency, replay, reversal and rollback after a saved output. Correct existing six-decimal stock valuation is reused. New-posting document lines now receive a deterministic cent residual so their display totals match the document total; old costs and line totals are preserved. Sorting/production details expose saved input/output cost reconciliation and old rounding differences. Source ancestry is explicitly labelled estimated, with the existing proportional method retained as instructed.

Fresh evidence: build passed with zero warnings/errors; the actual SQL runner passed **717 checks**, now reconciling every fixture batch's quantity and cost; the real MVC/SQL harness passed **37 HTTP checks**. Disposable databases were removed; no application database was changed. EF reported no pending model changes; no migration is required. [docs/TASK-046.md](docs/TASK-046.md) records the precise changed files, expected numeric fixtures, verification and manual steps.

Automatic capitalization/deduplication of generic Expense records awaits TASK-045 eligibility and identity rules. General overhead allocation, a different sellable-waste valuation, full-loss/exceptional-loss accounting and late-cost/historical adjustments remain stopped pending their exact approved policies. No default was invented. TASK-045/047/048/049 remain planned; work stops after TASK-046.

## 12. TASK-047 implementation addendum (8 October 2026)

Following the user's subsequent TASK-047 instruction, sale COGS now has a complete saved-allocation workflow and Finance-authorized MVC displays. Correct existing FIFO/manual consumption, partial/final cost residuals, posting lock/fingerprint and cancellation reversals are reused. Each allocation saves its effective six-decimal UnitCost in addition to existing batch/quantity/Cost evidence. Sale details and filtered sale reports show revenue, saved COGS, gross profit and revenue-based gross margin; report summaries cover all matching lines across pages. Ordinary sale entry is unchanged. Cancelled details retain original evidence and current reports exclude cancelled documents with an explicit historical-period limitation.

Fresh evidence: `dotnet build` passed with zero warnings/errors; `scripts/test.ps1` passed **805 executed database checks**; the real MVC/SQL harness passed **26 HTTP checks**, including Admin/Owner access and Employee/anonymous denial. Fresh migration and legacy upgrade/downgrade/rejection tests passed on disposable databases, which were removed. EF reports no pending model changes. Migration `20261008133911_SaleAllocationUnitCost` backfills exclusively from saved allocation cost/quantity, rejecting invalid or incomplete historical quantity evidence. Existing costs/quantities/IDs/audit fields are preserved; allocation rowversions advance during backfill. No application database was migrated or changed. See [docs/TASK-047.md](docs/TASK-047.md) for files, exact expected values, deployment and manual checks.

TASK-044, TASK-046 core and TASK-047 are implemented. TASK-045 remains the expense-treatment dependency; TASK-048 factory profitability/price variance and TASK-049's broader accounting regression gate remain planned. General overhead allocation, replacement waste valuation, measured/source-profit attribution, late-cost adjustment and historical closing/reversal periods remain subject to explicit agreement. Saved gross margin does not establish complete factory net profit. Work stops after TASK-047.

## 13. TASK-048 reporting addendum (8 October 2026)

Following the user's TASK-048 instruction and explicit clarification, six real Arabic RTL report sections now sit under Reports: material/source gross profitability, monthly gross profitability, weighted same-stage price variance, current grouped inventory valuation and signed expense movements. Historical saved COGS drives profit, never monthly purchase totals. Source reporting estimates revenue/cost/remaining value from saved proportional ancestry, preserves deterministic residuals and reconciles to actual sales. Partial sources are not labelled fully profitable or finalized. Collections, receivables/payables and current inventory value are separate metrics with explicit scope.

The user chose **disclose unclassified expenses and defer operating result**, and confirmed Mixed/SortedRaw as raw, Crushed as WIP, Granulated as finished and SellableWaste as waste. Approved period expense deductions, overhead allocation and final factory operating profit remain unavailable until TASK-045/policy approval. Linking an expense to a production document does not make it deductible, capitalized or unique. Existing historical inventory-closing limitations remain visible: valuation uses current balances with receipt-cohort date filtering, document cancellation uses current status, expense corrections and collection ledger movements use their own recorded business dates. No final monthly net-profit or historical-close claim is made.

Fresh verification: actual `scripts/test.ps1` runner passed **970 database checks**, including a separate migrated disposable reporting database and quantity/cost conservation; real MVC/SQL verification passed **52 HTTP checks** with all six screens and financial authorization. Build passed with zero warnings/errors; EF reports no pending model changes. No entity/schema/posting behavior changed, no migration is required, and no application database was modified. See [docs/TASK-048.md](docs/TASK-048.md) for exact expected values, attribution/date/filter contracts, files and manual steps.

TASK-048's clarified reporting scope is implemented. TASK-045 remains the expense-classification dependency; policy-dependent production costing, operating profit and historical closing remain deferred. TASK-049's broader accounting release gate remains planned. Work stops after TASK-048.

## 14. TASK-045 expense-classification addendum (8 October 2026)

Following the subsequent TASK-045 instruction, the user explicitly approved direct-expense entries **documenting costs already included in operations, with additional capitalization blocked**. New expenses now require category-independent direct/shared/period treatment. Direct evidence requires finalized sorting/production scope, optional actual input/output batch, stable unique receipt identity and capacity against saved operation DirectCost. Shared overhead stays unallocated. Expense entry/review never changes stock, posted operation costs or sale COGS. Existing posted expenses cannot be silently edited; dated full financial reversal preserves them.

Historical treatments remain null/unknown after migration. Admin/Owner may explicitly review an active unknown expense with a rowversion and reason; a separate one-time audited record supplies effective treatment without modifying original fields, timestamps or version. Reports show classifications/reviews and signed reversals. Known period expenses are deducted once; direct cost already in COGS is not deducted again. Unknown/shared/cancelled-operation evidence blocks approved operating results; each month's unresolved signed movements are checked independently, so later reversal does not falsely complete an earlier month. Recorded-cost operating results do not establish complete accrued costs or final accounting net profit.

Fresh evidence: clean build; **1,015 executed SQL business checks**, **38 expense MVC/SQL HTTP checks** and **52 reporting HTTP regressions**. Migration `20261008143052_ExpenseClassification` adds nullable historical fields and audited review/direct-reference tables with FKs/unique/check constraints. Upgrade preserves originals/rowversions and old service replay; downgrade works before classification and refuses afterwards to protect audit evidence. EF reports no pending model changes. All verification databases were disposable and removed; the application database was not migrated or modified. [docs/TASK-045.md](docs/TASK-045.md) records exact files, expected amounts, migration/deployment and manual steps.

TASK-044/045, TASK-046 core, TASK-047 and TASK-048's clarified reports are implemented. New/late cost capitalization, overhead allocation, waste revaluation, measured attribution, incurred-expense completeness and historical closing remain policy/workflow dependencies. TASK-049 remains planned. Work stops after TASK-045.

## 15. TASK-049 cross-month integration addendum (8 October 2026)

The subsequent TASK-049 instruction authorized testing and limited defect correction. The exact September–December scenario now passes against a dedicated GUID-named disposable SQL Server database, registered in the existing single-project executable runner. Persisted source inputs retain costs 8,000/5,000/10,000; direct cost 3,000 carries into 2,600 finished KG valued 26,000 while 400 discarded KG creates no inventory value. Two 1,000 KG sales retain COGS 10,000 each, revenues 14,000/13,000 and profits 4,000/3,000. Final cost 26,000 reconciles to COGS 20,000 plus 600 KG / 6,000 inventory; realized gross profit totals 7,000.

Fresh verification: `scripts/test.ps1` passes **1,111 database checks**, including **96 TASK-049 checks**, with zero build warnings/errors. Additional fixtures exercise cross-month partial processing, sorting/crushing/granulation, estimated root/immediate lineage, purchase/selling price changes, saved historical cost, direct-expense documentation without duplicate capitalization, period deductions, unallocated shared overhead disclosure, duplicate requests, a SQL failure after the first output save, concurrent sale/production and fractional residual conservation. Final database-wide assertions reconcile inventory, stage cost, all sale allocations and dated party obligations. EF reports no pending model changes. Test databases were removed; no application database was modified.

No production defects surfaced and no runtime code/schema changes or migration were required. Sellable-waste policy coverage is **blocked**, separately reported rather than counted as a passing test. Existing waste behavior is not policy approval. Additional/late capitalization, overhead allocation, measured attribution, complete incurred costs and effective-dated historical closing remain separate dependencies; the suite does not certify closed-period balances, physically verified origins or full accrued net profit. [docs/TASK-049.md](docs/TASK-049.md) contains coverage, exact results, the executed log, changed files and risks. Work stops after TASK-049.
