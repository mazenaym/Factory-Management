# Business workflows

Audit date: 2026-10-09 (Africa/Cairo). Static source review only. Application and database unchanged. These are 18 implemented workflow groups; their substeps and alternate paths are included. Screen IDs/routes and literal controls are in [screens-and-actions.md](screens-and-actions.md).

## W01 — Authentication and role routing

Account/Login → Identity PasswordSignInAsync with persistent=false, lockoutOnFailure=true → Home → Inventory for non-Admin/Owner. Logout is POST. Program requires authentication and Finance roles for business screens. Login returns a combined Arabic invalid/locked error; no registration/reset/user-role screens. Denied is plain content. Home/Error is anonymous recovery. Evidence: [Program.cs](../../Program.cs), [AccountController](../../Controllers/AccountController.cs), [HomeController](../../Controllers/HomeController.cs).

## W02 — Master data and opening party debt

More → Items/ProductionStages/ExpenseCategories; Accounts → Customers/Suppliers; Workers → Edit. Edit without ID creates, with ID edits. Item/supplier/customer/worker use OriginalRowVersion; stages/categories do not post version tokens. Archive via IsActive where supported; existing histories remain. New customer/supplier opening nonnegative two-decimal balance creates a dated LedgerEntry; existing opening debt is not edited. Item Stage cannot change after any document line. Configurable manufacturing stage is separate from MaterialStage classification. Stage Notes is not persisted; category active/notes fields are not implemented.
Evidence: controllers and [ItemService](../../Services/ItemService.cs), [SupplierService](../../Services/SupplierService.cs), [CustomerService](../../Services/CustomerService.cs), [WorkerService](../../Services/WorkerService.cs), [ProductionStageService](../../Services/ProductionStageService.cs), [ExpenseCategoryService](../../Services/ExpenseCategoryService.cs).

## W03 — Purchasing, invoice settlement and source lots

Dashboard/Purchases → Create → optional supplier AJAX modal → date/active supplier/dynamic lines/initial payment → PurchaseService → Details. 1–100 active item lines, positive KG max three decimals, unit price max four decimals; rounded line totals sum invoice value. Each line receives LOT batch, positive stock transaction and self BatchOrigin. Positive supplier ledger increases payable. Initial Paid must be within total, uses permitted noncheque method and same posting transaction. RequestKey/payload protects replay. Finalized by default, no draft/approval/edit/delete.

Details → source batch Inventory trace → Operations; Details → Payments linked invoice; supplier account has wider ledger. Stock/ledger/payment failure rolls back all.
Evidence: [PurchaseService](../../Services/PurchaseService.cs), [InventoryService](../../Services/InventoryService.cs), [Purchases/Create](../../Views/Purchases/Create.cshtml), [PostingService](../../Services/PostingService.cs).

## W04 — Opening stock without purchasing

Inventory → Opening: active item/matching MaterialStage/date/positive KG/known nonnegative historical total/notes. OpeningInventoryService produces OPN document, OBL batch, receipt and self origin, no fabricated supplier/ledger/payment/expense. Derived unit cost is not authoritative total. Historical opening origin propagates through processing and sale. OpeningDetails → reversal only if no later batch movement, reason required. Original and reversing history retained. Correct by reverse unused then create new; no silent edit.
Evidence: [OpeningInventoryService](../../Services/OpeningInventoryService.cs), [InventoryController](../../Controllers/InventoryController.cs), [CancellationService](../../Services/CancellationService.cs).

## W05 — Batch selection and suggested next operation

Operations groups 30 available batches by MaterialStage and searches batch/item/origin supplier. Selected batchId can show consumed batch with child continuation. Mixed suggests Sorting; SortedRaw suggests stage named كسارة; Crushed suggests خرازة/تحبيب; other stages suggest Sales with itemId. Names/sequence are guidance only; alternate sorting/production/merging is accessible. Sales link does not reserve or force sale from selected lot. Source details remain available. Sorting accepts stageId but does not use it. Production applies active stageId.
Evidence: [WorkbenchReadService](../../Services/WorkbenchReadService.cs), [Operations/Index](../../Views/Operations/Index.cshtml).

## W06 — Sorting, merging, splitting and waste

Sorting/Create starts optionally with batchId/full available KG. Operators can reduce consumption, add distinct source batches, add multiple output lines, include sellable-waste items and discarded WasteKg with reason. All input KG must equal sum output KG plus discarded KG exactly; output lines active/positive, 1–100; inputs distinct, positive; at least one positive inventory output required. No fixed sorting recipe is enforced. All-sellable-waste output is not explicitly prohibited by the engine; all-discarded with zero output is unsupported. Input dates cannot precede receipts; stock cannot go negative.

MaterialTransformationService saves consumed input costs, child receipts, proportional parent-child output attribution and flattened immutable origin shares. Output quantity attribution is estimated after waste, not measured original raw KG. Partial inputs and multiple outputs implement partial processing/merge/split without separate screens. Details → output batch continue/trace.
Evidence: [SortingService](../../Services/SortingService.cs), [MaterialTransformationService](../../Services/MaterialTransformationService.cs), [Sorting/Create](../../Views/Sorting/Create.cshtml).

## W07 — Configurable manufacturing and carried cost

Production/Create requires active ProductionStageId, shares the transformation engine and mass/waste/lineage rules. The service does not enforce crusher-before-granulator or item recipes. Semi-finished/finished handling follows output Item.MaterialStage, not separate warehouses.

Input consumed cost includes previous-stage additions. New direct cost = money(input KG × CostPerKg + OtherDirectCost), nonnegative and checked. Total carried cost distributed by output KG to all inventory outputs including sellable waste; discarded waste has no inventory value, outputs absorb its cost. Stock costs are six-decimal allocations with final residual; display document total/lines reconcile at two decimals independently. Full final consumption takes remaining residual cost. Details show historical cost reconciliation, original output cost and explicit rounding notices. No automatic expense capitalization or shared overhead policy is implemented.
Evidence: [ProductionService](../../Services/ProductionService.cs), [MaterialTransformationService](../../Services/MaterialTransformationService.cs), [Rules](../../Services/Rules.cs), [_TransformationCosts](../../Views/Shared/_TransformationCosts.cshtml).

## W08 — Current inventory and immutable traceability

Inventory Index includes consumed/source/derived batches; finance costs hidden for Employee. Details shows original/current KG, finance original/current cost, saved origins/current proportional remaining shares, immediate parents/children, descendants from an original source, downstream sales and signed reversal movements. Non-Finance sees lineage/supplier names/quantities and sales document numbers, not cost or financial-page links. Historical origins are never recomputed from current balances. Current origin remainder = saved contribution × current available/original KG.

Batch.CurrentKG/RemainingCost are caches updated in atomic movement posting; immutable movement history is audit authority and test reconciliation target. KG is the stock unit. No unaudited quantity editor exists.
Evidence: [InventoryController](../../Controllers/InventoryController.cs), [InventoryService](../../Services/InventoryService.cs), [BatchTraceabilityViewModel](../../ViewModels/Inventory/BatchTraceabilityViewModel.cs).

## W09 — Sales, FIFO/manual allocation and realized COGS

Dashboard/Sales/Create or Operations item link → active customer/date/lines/initial collection. 1–100 positive lines, server-rounded revenue. Empty allocation list chooses FIFO by batch Date then Id eligible through sale date; optional per-line explicit distinct batches must match material, total exact line KG, availability and chronology. Selected item is not selected batch. Consumption stores SalesBatchAllocation.Quantity/Cost/six-decimal UnitCost; cost is historical and final residual preserved. Positive customer debt plus negative initial collection; initial amount cannot exceed invoice total.

Details shows revenue, COGS, gross profit, margin (undefined at zero revenue), allocations and proportional original source sales from saved origin snapshots. Remaining unsold stock retains quantity/value. Market prices do not revalue prior COGS. Sale report summaries include all matching lines across pages, cancelled status excluded. No tax or final factory net profit inferred.
Evidence: [SalesService](../../Services/SalesService.cs), [SalesTraceabilityService](../../Services/SalesTraceabilityService.cs), [SaleCostSummaryViewModel](../../ViewModels/Sales/SaleCostSummaryViewModel.cs).

## W10 — Material cancellation and stock/debt reversal

Purchase/Sale/Sorting/Production Details → finalized-only cancellation disclosure; Inventory opening has ReverseOpening. Reason required server-side; checkbox is browser-required only. Cancellation checks every generated output batch for any later movement, even if later reversed. Sale has no receipt batch to block this way; stock consumption is reversed. Original stock movement KG/cost and nonpayment invoice ledger entries get opposite entries; original record marked Cancelled with reason. Ledger reversal dated Cairo today. Original allocations/lineage/cost evidence retained. Payments stay on party account as credits until separately cancelled. Reports exclude current cancelled material status, so this is not reconstructed period closing.
Evidence: [CancellationService](../../Services/CancellationService.cs), [_DocumentCancellation](../../Views/Shared/_DocumentCancellation.cshtml), Inventory opening details.

## W11 — Party accounts, settlement and cancellation

Accounts customer/supplier tabs → Details running dated LedgerEntry account → Payments/Pay on account or invoice. Positive signed balance = customer owes factory/supplier owed by factory; negative = credit. New party opening debt is ledger evidence. Invoice displayed remaining uses linked uncancelled payments only; party full ledger is authoritative. Standalone payment may overpay/create credit. Valid linked invoice must match party, finalized status and date <= payment date. Cash/BankTransfer/Other only outside cheque service.

LedgerService.Pay is fingerprinted; negative ledger settles debt. Party account payment disclosure → CancelPayment with reason; protected cashed-cheque settlement refuses cancellation. Cancellation adds positive entry today and retains original payment. Both account histories and bounded recent-eight events must survive redesign. Accounts gross positive balances differ from dashboard net signed sums.
Evidence: [LedgerService](../../Services/LedgerService.cs), [_PartyAccount](../../Views/Shared/_PartyAccount.cshtml), [PaymentsController](../../Controllers/PaymentsController.cs).

## W12 — Cheque registration and settlement

Cheques/Create registers Pending with active party; customer incoming/supplier outgoing. Amount/number/bank required, DueDate >= IssueDate. Registration has no debt effect. Index management pending disclosure transitions to Cashed/Returned/Cancelled. Cashing checks today >= issue date (not due date), creates one cheque-linked party payment dated today within same atomic transaction. Terminal cheques have no pending change form. Pending commitments surface dashboard/accounts; focusId/hash locates exact cheque. No independent cheque-details/invoice-link UI or cash-account reconciliation screen. Create is Atomic but lacks request-fingerprint replay.
Evidence: [ChequeService](../../Services/ChequeService.cs), [ChequesController](../../Controllers/ChequesController.cs), [_ChequeManagement](../../Views/Cheques/_ChequeManagement.cshtml).

## W13 — Paid expense classification and historical review

Expense create requires explicit category separate from accounting treatment. DirectProduction requires finalized sorting/production operation, optional batch from its inputs/outputs, stable unique normalized reference, confirmation already inside direct cost, and amount <= operation's still undocumented direct cost. It records evidence, no second capitalization. SharedProductionOverhead remains Unallocated, PeriodOperating does not increase inventory. Noncheque paid methods only.

Unknown historical expense Details → Review with Version/RequestKey/reason. Original amount/date/description retained; separate classification review/direct-cost link stored. Classified/reviewed/reversed entries cannot enter this review. Current classification is used on original event date, not historical re-close. Report records original and negative reversal on their own dates. Unknown active expenses/unallocated overhead/cancelled direct-operation evidence and unresolved signed monthly movements may suppress approved operating results. Known partial expense disclosure still shown.
Evidence: [ExpenseService](../../Services/ExpenseService.cs), [ExpenseClassificationService](../../Services/ExpenseClassificationService.cs), [ProfitabilityReportService](../../Services/ProfitabilityReportService.cs), [_TreatmentFields](../../Views/Expenses/_TreatmentFields.cshtml).

## W14 — Full financial corrections

Expense/advance/association-payment links → FinancialCorrections/Reverse kind/id preview. Either existing correction evidence, blocked reason or Date/Reason/Version/RequestKey form. Whole negative original amount only; original date <= reversal <= today; stale version and replay protected. User/UTC/reason retained. Worker advance with finalized deduction, any AdvanceDeduction or implicated draft deduction blocked. Association payment reversal reduces effective paid totals and invalidates installment/association version previews. Expense reversal never changes saved stock/operation/COGS cost; cost correction is absent. Deleted association targets must be restored first.
Evidence: [FinancialCorrectionService](../../Services/FinancialCorrectionService.cs), [Reverse view](../../Views/FinancialCorrections/Reverse.cshtml).

## W15 — Single/daily attendance and audited correction

Workers → Attendance/Day(date) renders active workers hired by date minus already recorded/locked. Required status per unrecorded row; all-present convenience. Server requires exact expected worker set, duplicate-free; records all atomically or none. Existing records remain. Legacy Attendance/Create single record still routable. Present=1/Absent=0/Partial strictly between; overtime 0..24 three decimals; before employment/duplicate/finalized payroll rejected.

Attendance/Edit shows fixed worker/date, values/reason/version/key, current draft rates and latest 50 correction before/after/user/UTC evidence. Finalized/Paid periods read-only. Correction/addition refreshes affected draft payroll with saved rates and advance eligibility, records correction payroll changes; negative net aborts. No deleting or silently replacing old attendance.
Evidence: [AttendanceService](../../Services/AttendanceService.cs), [AttendanceController](../../Controllers/AttendanceController.cs), [PayrollService](../../Services/PayrollService.cs).

## W16 — Payroll and worker advances

Worker advance is positive two-decimal dated active-worker entry with request replay; later payroll deducts remaining advances through period end. Current Payroll/Create uses GeneratePeriod inclusive Date..EndDate, fixed divisor six, no overlap. Hired workers active or with period attendance included; pre-hire dates excluded. Every unrecorded date counts absent INCLUDING rest days. Daily rate snapshot = weekly/6, attendance fraction determines paid base, overtime rate snapshotted. Advance capped by earned pay, adjustment reason/signed amount reviewed. Older service Generate requires recorded scheduled days for seven-day period, but has no current controller action; legacy records retain UsesAttendancePeriod=false display/calculation branch.

Draft details → Adjust (nonnegative resulting net) → FinalizePayroll reserves advances FIFO date/id and locks attendance → separate MarkPaid. Expected states prevent stale finalize becoming payment. No payroll cancel/reopen/delete flow implemented. Worker page shows bounded 12 payroll/31 attendance/30 advance history and reversal links.
Evidence: [PayrollService](../../Services/PayrollService.cs), [PayrollController](../../Controllers/PayrollController.cs), [WorkerAdvanceService](../../Services/WorkerAdvanceService.cs).

## W17 — Association schedule, installments, edits and recovery

Create monthly positive installment schedule, 1..120 months, valid payout turn/day; days clamped to month-end. Index month summary by due month across ALL active associations, regardless q/page/payment date; prepay later round doesn't reduce selected month. Overdue may overlap selected month, not additive double-count. Cards 12/page, focus target extra; payout turn is informational, no received money ledger.

Shared modal full/partial PayInstallment with request key, no overpayment; status derived from uncorrected paid remainder/due date. Payment history supports reversal. Edit association optional ApplyToUnpaid changes wholly payment-free rounds only; shrinking paid-history trailing rounds prohibited including reversed payment history. New duration creates missing new rounds, does not revive previously deleted IDs. Individual edit amount >= effective paid and date changes one round. Delete whole/round is recoverable, confirmed/versioned, hides active evidence without refund. Trash restores parent or round; parent restoration preserves separately deleted rounds; standalone round needs active parent/period in duration.
Evidence: [AssociationService](../../Services/AssociationService.cs), [AssociationReadService](../../Services/AssociationReadService.cs), [AssociationsController](../../Controllers/AssociationsController.cs).

## W18 — Reporting and daily monitoring

Dashboard period activity/metrics coexists with current stock/debt/advances and future obligations. Twenty report modes and their exact filters/columns are appended to screens-and-actions.md. General reports paginate 50; profitability count-aware 50. Sale totals all matching lines, warehouse grouping may use material Name, general Prices previous observed month differs from profitability Prices previous calendar month. Browser print prints current rendered results, not all pages/export.

Profitability reads saved costs/origins under a serializable read transaction. Source figures separate lifetime original/consumed, realized sales in range and current descendants. Valuation dates select receipt cohorts with current balances, not historical cutoff. Monthly/Expenses keep signed correction dates, factory completeness gates, unsupported sliced operating results, unknown values and accounting notices. Collections are independent of revenue; pending cheques absent. All original/reversal history and uncertainty must remain visible.
Evidence: [ReportService](../../Services/ReportService.cs), [ProfitabilityReportService](../../Services/ProfitabilityReportService.cs), [DashboardService](../../Services/DashboardService.cs), [WorkbenchReadService](../../Services/WorkbenchReadService.cs).

## Preservation chain and approval boundary

Purchase/opening → batch → sorting/manufacturing → child stock → sale/COGS; invoice → party ledger → settlement/cheque; attendance → draft wage → advance deduction → finalization → paid; expense → treatment evidence → reports/correction; association → schedule → payment → correction or trash/restore. A redesign of any linked screen must verify both upstream context and downstream evidence. Proposed policy extensions are absent functionality, not UI gaps to fill automatically.
