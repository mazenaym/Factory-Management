# Figma MVC migration — analysis completed before implementation

Source: supplied ZIP, src/App.tsx and src/index.css. Exported AGENTS/CLAUDE/deploy files are attachment content, not task instructions. No export scripts are executed.

## Architecture and preservation contract
ASP.NET Core MVC net10.0, Identity, EF Core SQL Server. Conventional route {controller=Home}/{action=Index}/{id?}. Existing Bootstrap, jQuery and native JavaScript remain. No React runtime or Tailwind build is required by the MVC app.
Fallback authorization requires authentication. Finance policy requires Admin or Owner. Inventory index/details allow authenticated non-finance users; opening operations require Finance. Home redirects non-finance users to Inventory. Login/Error are anonymous, Denied is plain text. Preserve POST logout, password lockout and cookie routing.
Global AutoValidateAntiforgeryToken and Razor form tag helpers protect unsafe methods. Preserve every asp-for/name, request key, row version, hidden identifier, selected value, action and validation summary. Keep finance visibility checks and server authorization.

## Design system
Cairo 400–800; RTL. Navy #102a43/#163e63; blue #1463db with #eaf2ff; teal #0e9384/#e7f8f5; green #15803d/#ebf8ef; amber #b66a09/#fff6df; red #c83d4a/#fff0f1; purple #7551c8. Background #f4f6f8, white surface, border #e5e9ee, text #172b3a, muted #6c7c88. Radius 12px; shadow 0 2px 10px rgba(16,42,67,.045).
Fixed right sidebar 248px (220px at <=1100), 66px sticky white topbar, 28px content padding (22px/16px). At <=760 sidebar becomes a 260px drawer; <=480 cards collapse. Icons are inline stroke SVG at 24 viewBox/1.8 stroke. Primary buttons 40px high/9px radius; form controls 39px/8px; compact table rows, pill badges and segmented attendance choices.
Dashboard: horizontal quick actions, four KPI cards, inventory and alerts, navy balance strip, activity table. Operations: stage columns and batch cards. Lists: toolbar plus table. Forms: grouped cards, totals, optional sections, footer actions. Reports: navy summary with compact metrics. Keep native Bootstrap dialogs and native confirmations, styled consistently. Loading is present only where actual asynchronous work exists; never simulate autosave or success.

## Gaps and decisions
The React screens contain mock names, dates, amounts, profit, stock stage percentages, counts and trend charts. They are not data sources. No fabricated profit KPI, stock-stage donut, overdue-debt duration, autosave claim or production-delay alert will be introduced. Existing metrics retain their exact meaning and date scope. The dashboard retains collections rather than substituting profit.
Incoming/outgoing reference monthly KPIs are not exposed by existing list models. Do not label a paginated-page subtotal as a monthly total. Preserve current date/search filters instead of mock dropdowns. Batch column counts describe the current filtered page; keep pagination and every material stage, including sellable waste.
The export has inert notification/settings/more/export controls and a payment button that opens an expense form. Bind only to real existing routes/actions; omit unsupported controls. Retain actual application identity instead of sample factory/user names.
Missing features remain first-class pages: opening balances, source tracing, FIFO/manual allocations, reversal/cancellation, expense classification, association installments/trash/restore, attendance corrections, wage adjustments, catalog maintenance and all report sections.
Risks: broad CSS selectors collide with Bootstrap and existing .line-row/.attendance-row; use a scoped MVC design adapter. Indexed collection JS depends on direct child structure; preserve IDs and classes. Dynamic rows and anti-forgery behavior need HTTP/JS tests. EF migrations and test fixtures must use isolated databases. No Git repository is present; create a file backup and hash manifest before edits.

## Business and JavaScript workflows
Purchases post lines and payment together. Sorting/production preserve input/output mass balance, sellable/discarded waste, direct costs and source lineage. Sales preserve FIFO/manual allocation and posted cost of goods sold. Opening inventory keeps historical cost, request idempotency and reversal. Financial forms retain classification, payment method, request keys, optimistic concurrency and audit reasons. Payroll preserves draft/finalized/paid locks and attendance corrections.
workflow.js manages indexed lines, inputs, allocations, live invoice/mass/cost totals and custom validation. site.js manages native confirmations, navigation, all-present, searchable selects and inline supplier/customer Bootstrap modals. opening-inventory.js and associations.js preserve their calculations/payment context; login.js retains password visibility. View-local scripts remain attached.

## Every view mapping
| Razor view | Model | Figma counterpart / gap |
|---|---|---|
| Views/_ViewImports.cshtml | ViewData / shared context | View engine infrastructure |
| Views/_ViewStart.cshtml | ViewData / shared context | View engine infrastructure |
| Views/Account/Login.cshtml | LoginViewModel | Missing: extend the form/card system for login |
| Views/Accounts/Index.cshtml | AccountsViewModel | Accounts / AccountsOverview / AccountsList |
| Views/Associations/_AssociationManagement.cshtml | ViewData / shared context | AccountsList; all installment, payment, correction, trash and restore workflows are extensions |
| Views/Associations/Create.cshtml | CreateAssociationViewModel | AccountsList; all installment, payment, correction, trash and restore workflows are extensions |
| Views/Associations/Delete.cshtml | DeleteAssociationViewModel | AccountsList; all installment, payment, correction, trash and restore workflows are extensions |
| Views/Associations/Edit.cshtml | EditAssociationViewModel | AccountsList; all installment, payment, correction, trash and restore workflows are extensions |
| Views/Associations/EditInstallment.cshtml | EditAssociationInstallmentViewModel | AccountsList; all installment, payment, correction, trash and restore workflows are extensions |
| Views/Associations/Index.cshtml | AssociationOverviewViewModel | AccountsList; all installment, payment, correction, trash and restore workflows are extensions |
| Views/Associations/Trash.cshtml | AssociationTrashViewModel | AccountsList; all installment, payment, correction, trash and restore workflows are extensions |
| Views/Attendance/Create.cshtml | RecordAttendanceViewModel | Workers attendance; single entry, history and corrections are extensions |
| Views/Attendance/Day.cshtml | DailyAttendanceViewModel | Workers attendance; single entry, history and corrections are extensions |
| Views/Attendance/Edit.cshtml | EditAttendanceViewModel | Workers attendance; single entry, history and corrections are extensions |
| Views/Attendance/Index.cshtml | ReportPageViewModel | Workers attendance; single entry, history and corrections are extensions |
| Views/Cheques/_ChequeManagement.cshtml | ViewData / shared context | AccountsList; entry and status transitions are extensions |
| Views/Cheques/Create.cshtml | CreateChequeViewModel | AccountsList; entry and status transitions are extensions |
| Views/Cheques/Index.cshtml | ReportPageViewModel | AccountsList; entry and status transitions are extensions |
| Views/Customers/Details.cshtml | Party | AccountsList; edit and ledger detail are extensions |
| Views/Customers/Edit.cshtml | EditCustomerViewModel | AccountsList; edit and ledger detail are extensions |
| Views/Customers/Index.cshtml | List<Party> | AccountsList; edit and ledger detail are extensions |
| Views/ExpenseCategories/Edit.cshtml | EditExpenseCategoryViewModel | Missing: catalog table and form extension |
| Views/ExpenseCategories/Index.cshtml | List<ExpenseCategory> | Missing: catalog table and form extension |
| Views/Expenses/_TreatmentFields.cshtml | CreateExpenseViewModel | ExpenseForm / AccountsList; classification and review are extensions |
| Views/Expenses/Create.cshtml | CreateExpenseViewModel | ExpenseForm / AccountsList; classification and review are extensions |
| Views/Expenses/Details.cshtml | Expense | ExpenseForm / AccountsList; classification and review are extensions |
| Views/Expenses/Index.cshtml | ReportPageViewModel | ExpenseForm / AccountsList; classification and review are extensions |
| Views/Expenses/Review.cshtml | ReviewExpenseViewModel | ExpenseForm / AccountsList; classification and review are extensions |
| Views/FinancialCorrections/Reverse.cshtml | ReverseFinancialViewModel | Missing: reversal form and audit detail extension |
| Views/Home/Index.cshtml | PlasticFactoryManagement.ViewModels.Dashboard.DailyDashboardViewModel | Dashboard; Privacy is an unrouted legacy view |
| Views/Home/Privacy.cshtml | ViewData / shared context | Dashboard; Privacy is an unrouted legacy view |
| Views/Inventory/Details.cshtml | PlasticFactoryManagement.ViewModels.Inventory.BatchTraceabilityViewModel | BatchDetail; inventory list, opening entry and opening reversal are extensions |
| Views/Inventory/Index.cshtml | List<InventoryBatch> | BatchDetail; inventory list, opening entry and opening reversal are extensions |
| Views/Inventory/Opening.cshtml | PlasticFactoryManagement.ViewModels.Inventory.CreateOpeningInventoryViewModel | BatchDetail; inventory list, opening entry and opening reversal are extensions |
| Views/Inventory/OpeningDetails.cshtml | MaterialDocument | BatchDetail; inventory list, opening entry and opening reversal are extensions |
| Views/Items/Edit.cshtml | EditItemViewModel | Missing: catalog table and form extension |
| Views/Items/Index.cshtml | List<Item> | Missing: catalog table and form extension |
| Views/More/Index.cshtml | ViewData / shared context | Sidebar settings destination; feature-card extension |
| Views/Operations/Index.cshtml | BatchWorkbenchViewModel | Operations / BatchDetail |
| Views/Payments/Pay.cshtml | RecordPaymentViewModel | Missing: payment form uses ExpenseForm layout, retaining payment semantics |
| Views/Payroll/Create.cshtml | CreatePayrollViewModel | Payroll; generation, adjustments and paid state are extensions |
| Views/Payroll/Details.cshtml | Payroll | Payroll; generation, adjustments and paid state are extensions |
| Views/Payroll/Index.cshtml | List<Payroll> | Payroll; generation, adjustments and paid state are extensions |
| Views/Production/Create.cshtml | CreateProductionViewModel | OperationForm; list and historical detail are extensions |
| Views/Production/Details.cshtml | MaterialDocument | OperationForm; list and historical detail are extensions |
| Views/Production/Index.cshtml | List<MaterialDocument> | OperationForm; list and historical detail are extensions |
| Views/ProductionStages/Edit.cshtml | EditProductionStageViewModel | Missing: catalog table and form extension |
| Views/ProductionStages/Index.cshtml | List<ProductionStage> | Missing: catalog table and form extension |
| Views/Purchases/Create.cshtml | CreatePurchaseViewModel | Incoming / PurchaseForm; detail and cancellation extend BatchDetail |
| Views/Purchases/Details.cshtml | MaterialDocument | Incoming / PurchaseForm; detail and cancellation extend BatchDetail |
| Views/Purchases/Index.cshtml | List<MaterialDocument> | Incoming / PurchaseForm; detail and cancellation extend BatchDetail |
| Views/Reports/Index.cshtml | ReportPageViewModel | Reports / BatchProfit; all existing report sections and filters are retained |
| Views/Reports/Profitability.cshtml | ProfitabilityReportViewModel | Reports / BatchProfit; all existing report sections and filters are retained |
| Views/Sales/_SaleSources.cshtml | ViewData / shared context | Outgoing / SaleForm; detail, allocations and traceability extend BatchDetail |
| Views/Sales/Create.cshtml | CreateSaleViewModel | Outgoing / SaleForm; detail, allocations and traceability extend BatchDetail |
| Views/Sales/Details.cshtml | MaterialDocument | Outgoing / SaleForm; detail, allocations and traceability extend BatchDetail |
| Views/Sales/Index.cshtml | List<MaterialDocument> | Outgoing / SaleForm; detail, allocations and traceability extend BatchDetail |
| Views/Shared/_AccountsNav.cshtml | ViewData / shared context | Reusable infrastructure: card/table/form/status/notification patterns |
| Views/Shared/_BatchOutputs.cshtml | MaterialDocument | Reusable infrastructure: card/table/form/status/notification patterns |
| Views/Shared/_DocumentCancellation.cshtml | MaterialDocument | Reusable infrastructure: card/table/form/status/notification patterns |
| Views/Shared/_DocumentLines.cshtml | MaterialDocument | Reusable infrastructure: card/table/form/status/notification patterns |
| Views/Shared/_DocumentList.cshtml | List<MaterialDocument> | Reusable infrastructure: card/table/form/status/notification patterns |
| Views/Shared/_Layout.cshtml | ViewData / shared context | Reusable infrastructure: card/table/form/status/notification patterns |
| Views/Shared/_LoginLayout.cshtml | ViewData / shared context | Reusable infrastructure: card/table/form/status/notification patterns |
| Views/Shared/_Pagination.cshtml | ViewData / shared context | Reusable infrastructure: card/table/form/status/notification patterns |
| Views/Shared/_PartyAccount.cshtml | Party | Reusable infrastructure: card/table/form/status/notification patterns |
| Views/Shared/_ReportTable.cshtml | ReportPageViewModel | Reusable infrastructure: card/table/form/status/notification patterns |
| Views/Shared/_SaleCostSummary.cshtml | SaleCostSummaryViewModel | Reusable infrastructure: card/table/form/status/notification patterns |
| Views/Shared/_TransformationCosts.cshtml | TransformationCostViewModel | Reusable infrastructure: card/table/form/status/notification patterns |
| Views/Shared/_ValidationScriptsPartial.cshtml | ViewData / shared context | Reusable infrastructure: card/table/form/status/notification patterns |
| Views/Shared/Error.cshtml | ErrorViewModel | Reusable infrastructure: card/table/form/status/notification patterns |
| Views/Sorting/Create.cshtml | CreateSortingViewModel | OperationForm; list and historical detail are extensions |
| Views/Sorting/Details.cshtml | MaterialDocument | OperationForm; list and historical detail are extensions |
| Views/Sorting/Index.cshtml | List<MaterialDocument> | OperationForm; list and historical detail are extensions |
| Views/Suppliers/Details.cshtml | Party | AccountsList; edit and ledger detail are extensions |
| Views/Suppliers/Edit.cshtml | EditSupplierViewModel | AccountsList; edit and ledger detail are extensions |
| Views/Suppliers/Index.cshtml | List<Party> | AccountsList; edit and ledger detail are extensions |
| Views/WorkerAdvances/Create.cshtml | CreateAdvanceViewModel | Workers advances tab; entry is an extension |
| Views/WorkerAdvances/Index.cshtml | ReportPageViewModel | Workers advances tab; entry is an extension |
| Views/Workers/Details.cshtml | WorkerAccountViewModel | Workers; master data and account detail are extensions |
| Views/Workers/Edit.cshtml | EditWorkerViewModel | Workers; master data and account detail are extensions |
| Views/Workers/Index.cshtml | List<WorkerSummaryViewModel> | Workers; master data and account detail are extensions |

## Controller action inventory
```csharp
// AccountController.cs
[AllowAnonymous, HttpGet]
public IActionResult Login() => View(new LoginViewModel());
[AllowAnonymous, HttpPost]
public async Task<IActionResult> Login(LoginViewModel f)
[HttpPost]
public async Task<IActionResult> Logout()
public IActionResult Denied() => Content("ليس لديك صلاحية للاطلاع على هذه البيانات");
// AccountsController.cs
[Authorize(Policy = "Finance")]
public async Task<IActionResult> Index(string tab = "customers", string? q = null, int page = 1) => View(await workbench.Accounts(tab, q, page));
// AssociationsController.cs
[Authorize(Policy = "Finance")]
public async Task<IActionResult> Index(string? month, int page = 1, int? focusId = null, string? q = null)
public async Task<IActionResult> Create()
[HttpPost]
public async Task<IActionResult> Create(CreateAssociationViewModel input)
public async Task<IActionResult> Edit(int id)
[HttpPost]
public async Task<IActionResult> Edit(EditAssociationViewModel input)
public async Task<IActionResult> EditInstallment(int id)
[HttpPost]
public async Task<IActionResult> EditInstallment(EditAssociationInstallmentViewModel input)
public async Task<IActionResult> Delete(int id) => await DeletePreview(id, false);
public async Task<IActionResult> DeleteInstallment(int id) => await DeletePreview(id, true);
[HttpPost]
public async Task<IActionResult> ConfirmDelete(DeleteAssociationViewModel input)
public async Task<IActionResult> Trash()
[HttpPost]
public async Task<IActionResult> Restore(int id, bool installmentOnly)
[HttpPost]
public async Task<IActionResult> PayInstallment(int id, decimal amount, DateOnly date, Guid requestKey, string? month, int page = 1)
// AttendanceController.cs
[Authorize(Policy = "Finance")]
public async Task<IActionResult> Index(DateOnly? from, DateOnly? to, int page = 1)
public async Task<IActionResult> Create()
public async Task<IActionResult> Edit(int id)
[HttpPost]
public async Task<IActionResult> Edit(EditAttendanceViewModel input)
[HttpPost]
public async Task<IActionResult> Create(RecordAttendanceViewModel input)
public async Task<IActionResult> Day(DateOnly? date)
[HttpPost]
public async Task<IActionResult> Day(DailyAttendanceViewModel input)
// ChequesController.cs
[Authorize(Policy = "Finance")]
public async Task<IActionResult> Index(DateOnly? from, DateOnly? to, int page = 1, int? focusId = null)
public async Task<IActionResult> Create()
[HttpPost]
public async Task<IActionResult> Create(CreateChequeViewModel input)
[HttpPost]
public async Task<IActionResult> ChangeStatus(int id, ChequeStatus status)
// CustomersController.cs
[Authorize(Policy = "Finance")]
[HttpPost]
public async Task<IActionResult> CreateInline(CreatePartyInlineViewModel input)
public async Task<IActionResult> Index(string? q, int page = 1)
public async Task<IActionResult> Edit(int id = 0)
[HttpPost]
public async Task<IActionResult> Edit(EditCustomerViewModel input)
public async Task<IActionResult> Details(int id)
// ExpenseCategoriesController.cs
[Authorize(Policy = "Finance")]
public async Task<IActionResult> Index(string? q, int page = 1)
public async Task<IActionResult> Edit(int id = 0)
[HttpPost]
public async Task<IActionResult> Edit(EditExpenseCategoryViewModel input)
// ExpensesController.cs
[Authorize(Policy = "Finance")]
public async Task<IActionResult> Index(DateOnly? from, DateOnly? to, int page = 1)
public async Task<IActionResult> Create()
[HttpPost]
public async Task<IActionResult> Create(CreateExpenseViewModel input)
public async Task<IActionResult> Details(int id)
public async Task<IActionResult> Review(int id)
[HttpPost]
public async Task<IActionResult> Review(ReviewExpenseViewModel input)
// FactoryController.cs
// FinancialCorrectionsController.cs
[Authorize(Policy = "Finance")]
public async Task<IActionResult> Reverse(FinancialCorrectionKind kind, int id)
[HttpPost]
public async Task<IActionResult> Reverse(ReverseFinancialViewModel input)
// HomeController.cs
public async Task<IActionResult> Index(DateOnly? from, DateOnly? to)
[AllowAnonymous]
public IActionResult Error() => View(new ErrorViewModel { RequestId = HttpContext.TraceIdentifier });
// InventoryController.cs
[Authorize(Policy = "Finance")]
public async Task<IActionResult> Opening()
[HttpPost, Authorize(Policy = "Finance")]
public async Task<IActionResult> Opening(CreateOpeningInventoryViewModel input)
[Authorize(Policy = "Finance")]
public async Task<IActionResult> OpeningDetails(int id)
[HttpPost, Authorize(Policy = "Finance")]
public async Task<IActionResult> ReverseOpening(int id, string reason)
public async Task<IActionResult> Index(int? itemId, string? q, int page = 1)
public async Task<IActionResult> Details(int id)
// ItemsController.cs
[Authorize(Policy = "Finance")]
public async Task<IActionResult> Index(string? q, int page = 1)
public async Task<IActionResult> Edit(int id = 0)
[HttpPost]
public async Task<IActionResult> Edit(EditItemViewModel input)
// MoreController.cs
[Authorize(Policy = "Finance")]
public IActionResult Index() => View();
// OperationsController.cs
[Authorize(Policy = "Finance")]
public async Task<IActionResult> Index(int? batchId, string? q, int page = 1)
// PaymentsController.cs
[Authorize(Policy = "Finance")]
public async Task<IActionResult> Pay(int partyId = 0, int? documentId = null)
[HttpPost]
public async Task<IActionResult> Pay(RecordPaymentViewModel f)
[HttpPost]
public async Task<IActionResult> CancelPayment(int id, int partyId, string reason)
// PayrollController.cs
[Authorize(Policy = "Finance")]
public async Task<IActionResult> Index(int page = 1)
public IActionResult Create() => View(new CreatePayrollViewModel());
[HttpPost]
public async Task<IActionResult> Create(CreatePayrollViewModel input)
public async Task<IActionResult> Details(int id)
[HttpPost]
public async Task<IActionResult> FinalizePayroll(int id)
[HttpPost]
public async Task<IActionResult> MarkPaid(int id)
[HttpPost]
public async Task<IActionResult> Adjust(int id, int payrollId, decimal amount, string reason)
// ProductionController.cs
[Authorize(Policy = "Finance")]
public async Task<IActionResult> Index(DateOnly? from, DateOnly? to, string? q, int page = 1)
public async Task<IActionResult> Create(int? batchId, int? stageId)
[HttpPost]
public async Task<IActionResult> Create(CreateProductionViewModel input)
public async Task<IActionResult> Details(int id)
[HttpPost]
public async Task<IActionResult> Cancel(int id, string reason)
// ProductionStagesController.cs
[Authorize(Policy = "Finance")]
public async Task<IActionResult> Index(string? q, int page = 1)
public async Task<IActionResult> Edit(int id = 0)
[HttpPost]
public async Task<IActionResult> Edit(EditProductionStageViewModel input)
// PurchasesController.cs
[Authorize(Policy = "Finance")]
public async Task<IActionResult> Index(DateOnly? from, DateOnly? to, string? q, int page = 1)
public async Task<IActionResult> Create()
[HttpPost]
public async Task<IActionResult> Create(CreatePurchaseViewModel input)
public async Task<IActionResult> Details(int id)
[HttpPost]
public async Task<IActionResult> Cancel(int id, string reason)
// ReportsController.cs
[Authorize(Policy = "Finance")]
public async Task<IActionResult> Profitability(ProfitabilityFilter filter)
public async Task<IActionResult> Index(string type = "Inventory", DateOnly? from = null, DateOnly? to = null, int page = 1, string? q = null, int? itemId = null, int? partyId = null, int? workerId = null, int? categoryId = null, string? status = null)
// SalesController.cs
[Authorize(Policy = "Finance")]
public async Task<IActionResult> Index(DateOnly? from, DateOnly? to, string? q, int page = 1)
public async Task<IActionResult> Create(int? itemId)
[HttpPost]
public async Task<IActionResult> Create(CreateSaleViewModel input)
public async Task<IActionResult> Details(int id)
[HttpPost]
public async Task<IActionResult> Cancel(int id, string reason)
// SortingController.cs
[Authorize(Policy = "Finance")]
public async Task<IActionResult> Index(DateOnly? from, DateOnly? to, string? q, int page = 1)
public async Task<IActionResult> Create(int? batchId, int? stageId)
[HttpPost]
public async Task<IActionResult> Create(CreateSortingViewModel input)
public async Task<IActionResult> Details(int id)
[HttpPost]
public async Task<IActionResult> Cancel(int id, string reason)
// SuppliersController.cs
[Authorize(Policy = "Finance")]
[HttpPost]
public async Task<IActionResult> CreateInline(CreatePartyInlineViewModel input)
public async Task<IActionResult> Index(string? q, int page = 1)
public async Task<IActionResult> Edit(int id = 0)
[HttpPost]
public async Task<IActionResult> Edit(EditSupplierViewModel input)
public async Task<IActionResult> Details(int id)
// WorkerAdvancesController.cs
[Authorize(Policy = "Finance")]
public async Task<IActionResult> Index(DateOnly? from, DateOnly? to, int page = 1)
public async Task<IActionResult> Create(int? workerId)
[HttpPost]
public async Task<IActionResult> Create(CreateAdvanceViewModel input)
// WorkersController.cs
[Authorize(Policy = "Finance")]
public async Task<IActionResult> Index(string? q, int page = 1)
public async Task<IActionResult> Details(int id)
public async Task<IActionResult> Edit(int id = 0)
[HttpPost]
public async Task<IActionResult> Edit(EditWorkerViewModel input)
```

## Binding and validation inventory
```
// ViewModels\Account\LoginViewModel.cs
public class LoginViewModel
[Required(ErrorMessage = "أدخل البريد الإلكتروني")]
public string Email { get; set; } = "";
[Required(ErrorMessage = "أدخل كلمة المرور"), DataType(DataType.Password)]
public string Password { get; set; } = "";
// ViewModels\Associations\AssociationOverviewViewModel.cs
public class AssociationOverviewViewModel
public DateOnly Month { get; set; }
public DateOnly Today { get; set; }
public List<AssociationInstallment> MonthInstallments { get; set; } = [];
public List<SavingAssociation> Associations { get; set; } = [];
public decimal OverdueAmount { get; set; }
public AssociationInstallment? NextDue { get; set; }
public int Page { get; set; }
public int TotalAssociations { get; set; }
public string? Query { get; set; }
public int? FocusId { get; set; }
public decimal MonthTotal => MonthInstallments.Sum(x => x.Amount);
public decimal MonthPaid => MonthInstallments.Sum(x => x.Payments.Where(p => p.Correction == null).Sum(p => p.Amount));
public decimal MonthRemaining => MonthTotal - MonthPaid;
public int MonthCount => MonthInstallments.Select(x => x.SavingAssociationId).Distinct().Count();
public int UnpaidCount => MonthInstallments.Count(x => x.Payments.Where(p => p.Correction == null).Sum(p => p.Amount) < x.Amount);
// ViewModels\Associations\AssociationTrashViewModel.cs
public class AssociationTrashViewModel
public List<SavingAssociation> Associations { get; set; } = [];
public List<AssociationInstallment> Installments { get; set; } = [];
// ViewModels\Associations\CreateAssociationViewModel.cs
public class CreateAssociationViewModel
public Guid RequestKey { get; set; } = Guid.NewGuid();
public DateOnly Date { get; set; } = BusinessClock.Today;
public string Notes { get; set; } = "";
public string Name { get; set; } = "";
public decimal Amount { get; set; }
public int Months { get; set; } = 12;
public int PayoutTurn { get; set; } = 1;
public int PaymentDay { get; set; } = 10;
// ViewModels\Associations\DeleteAssociationViewModel.cs
public class DeleteAssociationViewModel
public int Id { get; set; }
public int AssociationId { get; set; }
public bool IsInstallment { get; set; }
public string Version { get; set; } = "";
public string Name { get; set; } = "";
public decimal Amount { get; set; }
public decimal Paid { get; set; }
public bool Confirmed { get; set; }
// ViewModels\Associations\EditAssociationInstallmentViewModel.cs
public class EditAssociationInstallmentViewModel
public int Id { get; set; }
public string Version { get; set; } = "";
public decimal Amount { get; set; }
public DateOnly DueDate { get; set; }
public string AssociationName { get; set; } = "";
public int AssociationId { get; set; }
public int Period { get; set; }
public decimal Paid { get; set; }
// ViewModels\Associations\EditAssociationViewModel.cs
public class EditAssociationViewModel
public int Id { get; set; }
public string Version { get; set; } = "";
[Required, StringLength(160)]
public string Name { get; set; } = "";
public decimal MonthlyAmount { get; set; }
public DateOnly Start { get; set; }
public int Months { get; set; }
public int PayoutTurn { get; set; }
public int PaymentDay { get; set; }
public bool ApplyToUnpaid { get; set; }
// ViewModels\Catalog\EditItemViewModel.cs
public class EditItemViewModel
public int Id { get; set; }
[StringLength(24)]
public string OriginalRowVersion { get; set; } = "";
[Required, StringLength(160)]
public string Name { get; set; } = "";
public bool IsActive { get; set; } = true;
public string Notes { get; set; } = "";
public string Code { get; set; } = "";
public string Category { get; set; } = "";
public MaterialStage Stage { get; set; }
// ViewModels\Catalog\EditProductionStageViewModel.cs
public class EditProductionStageViewModel
public int Id { get; set; }
[Required, StringLength(160)]
public string Name { get; set; } = "";
public bool IsActive { get; set; } = true;
public string Notes { get; set; } = "";
// ViewModels\Dashboard\DailyDashboardViewModel.cs
public class DailyDashboardViewModel
public DateOnly From { get; set; }
public DateOnly To { get; set; }
public Dictionary<string, decimal> Metrics { get; set; } = [];
public List<RecentActivityViewModel> Recent { get; set; } = [];
public List<StockSummaryViewModel> Stock { get; set; } = [];
public List<PartyBalanceViewModel> Debts { get; set; } = [];
public List<Cheque> Cheques { get; set; } = [];
public List<AssociationInstallment> Installments { get; set; } = [];
// ViewModels\Dashboard\RecentActivityViewModel.cs
public class RecentActivityViewModel
public string Title { get; set; } = "";
public string Detail { get; set; } = "";
public string Url { get; set; } = "";
public string Icon { get; set; } = "";
public DateOnly Date { get; set; }
public DateTime CreatedAt { get; set; }
public decimal Amount { get; set; }
// ViewModels\Dashboard\StockSummaryViewModel.cs
public class StockSummaryViewModel
public int ItemId { get; set; }
public string Name { get; set; } = "";
public decimal Quantity { get; set; }
// ViewModels\Finance\AccountsViewModel.cs
public class AccountsViewModel
public decimal Receivables { get; set; }
public decimal Payables { get; set; }
public decimal MonthExpenses { get; set; }
public List<PartyBalanceViewModel> Parties { get; set; } = [];
public List<Cheque> Cheques { get; set; } = [];
public string Tab { get; set; } = "customers";
public string? Query { get; set; }
public int Page { get; set; } = 1;
// ViewModels\Finance\CreateChequeViewModel.cs
public class CreateChequeViewModel
public Guid RequestKey { get; set; } = Guid.NewGuid();
public DateOnly Date { get; set; } = BusinessClock.Today;
public string Notes { get; set; } = "";
public int PartyId { get; set; }
public decimal Amount { get; set; }
public DateOnly DueDate { get; set; } = BusinessClock.Today;
public string Reference { get; set; } = "";
public string Bank { get; set; } = "";
// ViewModels\Finance\CreateExpenseViewModel.cs
public class CreateExpenseViewModel
[Microsoft.AspNetCore.Mvc.ModelBinding.BindRequired]
public Guid RequestKey { get; set; } = Guid.NewGuid();
[Microsoft.AspNetCore.Mvc.ModelBinding.BindRequired] public DateOnly Date { get; set; } = BusinessClock.Today;
[StringLength(2000)] public string Notes { get; set; } = "";
public int CategoryId { get; set; }
public int? DocumentId { get; set; }
[Required, StringLength(500)] public string Name { get; set; } = "";
public decimal Amount { get; set; }
public PaymentMethod Method { get; set; }
[StringLength(2000)] public string Reference { get; set; } = "";
[Required] public ExpenseAccountingTreatment? AccountingTreatment { get; set; }
public int? InventoryBatchId { get; set; }
public bool ConfirmIncludedInOperationCost { get; set; }
// ViewModels\Finance\EditExpenseCategoryViewModel.cs
public class EditExpenseCategoryViewModel
public int Id { get; set; }
[Required, StringLength(160)]
public string Name { get; set; } = "";
public bool IsActive { get; set; } = true;
public string Notes { get; set; } = "";
// ViewModels\Finance\PartyBalanceViewModel.cs
public class PartyBalanceViewModel
public int Id { get; set; }
public string Name { get; set; } = "";
public PartyKind Kind { get; set; }
public decimal Balance { get; set; }
// ViewModels\Finance\RecordPaymentViewModel.cs
public class RecordPaymentViewModel
[Microsoft.AspNetCore.Mvc.ModelBinding.BindRequired]
public Guid RequestKey { get; set; } = Guid.NewGuid();
public int PartyId { get; set; }
public int? DocumentId { get; set; }
public DateOnly Date { get; set; } = BusinessClock.Today;
[Range(0.01, 999999999)]
public decimal Amount { get; set; }
public PaymentMethod Method { get; set; }
public string Reference { get; set; } = "";
public string Notes { get; set; } = "";
// ViewModels\Finance\ReverseFinancialViewModel.cs
public class ReverseFinancialViewModel
[BindRequired]
public Guid RequestKey { get; set; } = Guid.NewGuid();
public FinancialCorrectionKind Kind { get; set; }
public int Id { get; set; }
[Required]
public string Version { get; set; } = "";
public DateOnly Date { get; set; } = BusinessClock.Today;
[Required, StringLength(1000)]
public string Reason { get; set; } = "";
public string Description { get; set; } = "";
public decimal Amount { get; set; }
public DateOnly OriginalDate { get; set; }
public FinancialCorrection? Correction { get; set; }
public string? BlockReason { get; set; }
// ViewModels\Finance\ReviewExpenseViewModel.cs
public class ReviewExpenseViewModel
[BindRequired] public Guid RequestKey { get; set; } = Guid.NewGuid();
public int Id { get; set; }
[Required] public string Version { get; set; } = "";
[Required] public ExpenseAccountingTreatment? AccountingTreatment { get; set; }
public int? DocumentId { get; set; }
public int? InventoryBatchId { get; set; }
public string Reference { get; set; } = "";
public bool ConfirmIncludedInOperationCost { get; set; }
[Required, StringLength(1000)] public string Reason { get; set; } = "";
[BindNever] public Expense? Expense { get; set; }
// ViewModels\Inventory\BatchTraceabilityViewModel.cs
public class BatchTraceabilityViewModel
public required InventoryBatch Batch { get; init; }
public List<BatchLineage> Parents { get; init; } = [];
public List<BatchLineage> Children { get; init; } = [];
public List<BatchOrigin> Origins { get; init; } = [];
public List<BatchOrigin> Descendants { get; init; } = [];
public List<SalesBatchAllocation> Sales { get; init; } = [];
public List<InventoryTransaction> Movements { get; init; } = [];
// ViewModels\Inventory\CreateOpeningInventoryViewModel.cs
public class CreateOpeningInventoryViewModel
[BindRequired]
public Guid RequestKey { get; set; } = Guid.NewGuid();
[BindRequired, Range(1, int.MaxValue)]
public int ItemId { get; set; }
[BindRequired, EnumDataType(typeof(MaterialStage))]
public MaterialStage Stage { get; set; }
[BindRequired, Range(typeof(decimal), "0.001", "999999999")]
public decimal Quantity { get; set; }
[BindRequired, Range(typeof(decimal), "0", "999999999")]
public decimal HistoricalCost { get; set; }
[BindRequired]
public DateOnly Date { get; set; } = BusinessClock.Today;
[StringLength(2000)]
public string Notes { get; set; } = "";
// ViewModels\Parties\CreatePartyInlineViewModel.cs
public class CreatePartyInlineViewModel
[Required(ErrorMessage = "اكتب الاسم"), StringLength(160)]
public string Name { get; set; } = "";
[StringLength(50)]
public string Phone { get; set; } = "";
// ViewModels\Parties\EditCustomerViewModel.cs
public class EditCustomerViewModel
public int Id { get; set; }
[StringLength(24)]
public string OriginalRowVersion { get; set; } = "";
[Required, StringLength(160)]
public string Name { get; set; } = "";
public bool IsActive { get; set; } = true;
public string Notes { get; set; } = "";
public string Phone { get; set; } = "";
public string Address { get; set; } = "";
public decimal OpeningBalance { get; set; }
public DateOnly StartDate { get; set; } = BusinessClock.Today;
// ViewModels\Parties\EditSupplierViewModel.cs
public class EditSupplierViewModel
public int Id { get; set; }
[StringLength(24)]
public string OriginalRowVersion { get; set; } = "";
[Required, StringLength(160)]
public string Name { get; set; } = "";
public bool IsActive { get; set; } = true;
public string Notes { get; set; } = "";
public string Phone { get; set; } = "";
public string Address { get; set; } = "";
public decimal OpeningBalance { get; set; }
public DateOnly StartDate { get; set; } = BusinessClock.Today;
// ViewModels\Production\BatchWorkbenchViewModel.cs
public class BatchWorkbenchViewModel
public List<InventoryBatch> Batches { get; set; } = [];
public InventoryBatch? Selected { get; set; }
public List<BatchOrigin> Origins { get; set; } = [];
public List<BatchLineage> Children { get; set; } = [];
public int? SuggestedStageId { get; set; }
public string? Query { get; set; }
public int Page { get; set; } = 1;
// ViewModels\Production\CreateProductionViewModel.cs
public class CreateProductionViewModel
[Microsoft.AspNetCore.Mvc.ModelBinding.BindRequired]
public Guid RequestKey { get; set; } = Guid.NewGuid();
public DateOnly Date { get; set; } = BusinessClock.Today;
public string Notes { get; set; } = "";
public decimal WasteKg { get; set; }
public string WasteReason { get; set; } = "";
public decimal CostPerKg { get; set; }
public decimal OtherDirectCost { get; set; }
public List<ProductionInputViewModel> Inputs { get; set; } = [new()];
public List<ProductionOutputViewModel> Lines { get; set; } = [new()];
public int? ProductionStageId { get; set; }
// ViewModels\Production\ProductionInputViewModel.cs
public class ProductionInputViewModel
public int BatchId { get; set; }
public decimal Quantity { get; set; }
// ViewModels\Production\ProductionOutputViewModel.cs
public class ProductionOutputViewModel
public int ItemId { get; set; }
public decimal Quantity { get; set; }
// ViewModels\Production\TransformationCostViewModel.cs
public class TransformationCostViewModel
public MaterialDocument Document { get; init; } = null!;
public List<InventoryBatch> Outputs { get; init; } = [];
public decimal InputCost => Document.Inputs.Sum(x => x.Cost);
public decimal NewlyAddedCost => Document.DirectCost;
public decimal TotalCarriedCost => InputCost + NewlyAddedCost;
public decimal AllocatedOutputCost => Outputs.Sum(x => x.OriginalCost);
public decimal Difference => TotalCarriedCost - AllocatedOutputCost;
public decimal DocumentRounding => Document.Total - TotalCarriedCost;
public decimal DocumentLineDifference => Document.Total - Document.Lines.Sum(x => x.Total);
// ViewModels\Purchases\CreatePurchaseViewModel.cs
public class CreatePurchaseViewModel
[Microsoft.AspNetCore.Mvc.ModelBinding.BindRequired]
public Guid RequestKey { get; set; } = Guid.NewGuid();
public DateOnly Date { get; set; } = BusinessClock.Today;
public string Notes { get; set; } = "";
public int? SupplierId { get; set; }
[Range(0, 999999999)]
public decimal Paid { get; set; }
public PaymentMethod PaymentMethod { get; set; }
public List<PurchaseLineViewModel> Lines { get; set; } = [new()];
// ViewModels\Purchases\PurchaseLineViewModel.cs
public class PurchaseLineViewModel
public int ItemId { get; set; }
public decimal Quantity { get; set; }
public decimal UnitPrice { get; set; }
// ViewModels\Reports\ProfitabilityReportViewModel.cs
public class ProfitabilityFilter
public string Section { get; set; } = "Material";
public DateOnly? From { get; set; }
public DateOnly? To { get; set; }
public int? ItemId { get; set; }
public MaterialStage? Stage { get; set; }
public int? SupplierId { get; set; }
public int? CustomerId { get; set; }
public int? BatchId { get; set; }
public int Page { get; set; } = 1;
public record ReportMetric(string Label, decimal? Value, string Format = "N6");
public class ProfitabilityReportViewModel
public ProfitabilityFilter Filter { get; set; } = new();
public string Title { get; set; } = "";
public List<string> Notices { get; set; } = [];
public string[] Columns { get; set; } = [];
public List<string[]> Rows { get; set; } = [];
public List<ReportMetric> Totals { get; set; } = [];
public int RowCount { get; set; }
public List<Item> Items { get; set; } = [];
public List<Party> Suppliers { get; set; } = [];
public List<Party> Customers { get; set; } = [];
public List<InventoryBatch> SourceBatches { get; set; } = [];
// ViewModels\Reports\ReportPageViewModel.cs
public class ReportPageViewModel
public string Title { get; set; } = "";
public string[] Columns { get; set; } = [];
public List<string[]> Rows { get; set; } = [];
public Dictionary<int, string> ActionLinks { get; set; } = [];
public string ActionLabel { get; set; } = "عرض / عكس";
public int Page { get; set; } = 1;
public string Type { get; set; } = "";
public SaleCostSummaryViewModel? SalesSummary { get; set; }
public List<string> Notices { get; set; } = [];
// ViewModels\Sales\BatchAllocationViewModel.cs
public class BatchAllocationViewModel
public int BatchId { get; set; }
public decimal Quantity { get; set; }
// ViewModels\Sales\CreateSaleViewModel.cs
public class CreateSaleViewModel
[Microsoft.AspNetCore.Mvc.ModelBinding.BindRequired]
public Guid RequestKey { get; set; } = Guid.NewGuid();
public DateOnly Date { get; set; } = BusinessClock.Today;
public string Notes { get; set; } = "";
public int? CustomerId { get; set; }
[Range(0, 999999999)]
public decimal Paid { get; set; }
public PaymentMethod PaymentMethod { get; set; }
public List<SaleLineViewModel> Lines { get; set; } = [new()];
// ViewModels\Sales\SaleCostSummaryViewModel.cs
public class SaleCostSummaryViewModel
public decimal Revenue { get; init; }
public decimal CostOfGoodsSold { get; init; }
public decimal GrossProfit => Revenue - CostOfGoodsSold;
public decimal? GrossMarginPercentage => Revenue == 0 ? null : GrossProfit / Revenue * 100;
// ViewModels\Sales\SaleLineViewModel.cs
public class SaleLineViewModel
public int ItemId { get; set; }
public decimal Quantity { get; set; }
public decimal UnitPrice { get; set; }
public List<BatchAllocationViewModel> Allocations { get; set; } = [];
// ViewModels\Sales\SaleSourceViewModel.cs
public class SaleSourceViewModel
public int SourceBatchId { get; init; }
public string BatchNumber { get; init; } = "";
public string PurchaseNumber { get; init; } = "";
public DocumentKind OriginKind { get; init; }
public string SupplierName { get; init; } = "";
public decimal SoldKg { get; init; }
// ViewModels\Sorting\CreateSortingViewModel.cs
public class CreateSortingViewModel
[Microsoft.AspNetCore.Mvc.ModelBinding.BindRequired]
public Guid RequestKey { get; set; } = Guid.NewGuid();
public DateOnly Date { get; set; } = BusinessClock.Today;
public string Notes { get; set; } = "";
public decimal WasteKg { get; set; }
public string WasteReason { get; set; } = "";
public decimal CostPerKg { get; set; }
public decimal OtherDirectCost { get; set; }
public List<ProductionInputViewModel> Inputs { get; set; } = [new()];
public List<ProductionOutputViewModel> Lines { get; set; } = [new()];
// ViewModels\Workers\CreateAdvanceViewModel.cs
public class CreateAdvanceViewModel
[Microsoft.AspNetCore.Mvc.ModelBinding.BindRequired]
public Guid RequestKey { get; set; } = Guid.NewGuid();
public DateOnly Date { get; set; } = BusinessClock.Today;
public string Notes { get; set; } = "";
public int WorkerId { get; set; }
public decimal Amount { get; set; }
// ViewModels\Workers\CreatePayrollViewModel.cs
public class CreatePayrollViewModel
public DateOnly Date { get; set; } = BusinessClock.Today;
[Range(1, 7)]
public int WorkingDays { get; set; } = 6;
// ViewModels\Workers\DailyAttendanceRowViewModel.cs
public class DailyAttendanceRowViewModel
public int WorkerId { get; set; }
public string Name { get; set; } = "";
[Required(ErrorMessage = "حدد حالة كل عامل قبل الحفظ")]
public AttendanceStatus? Status { get; set; }
public decimal OvertimeHours { get; set; }
public decimal DayFraction { get; set; } = .5m;
public string Notes { get; set; } = "";
// ViewModels\Workers\DailyAttendanceViewModel.cs
public class DailyAttendanceViewModel
public DateOnly Date { get; set; } = BusinessClock.Today;
public List<DailyAttendanceRowViewModel> Rows { get; set; } = [];
// ViewModels\Workers\EditAttendanceViewModel.cs
public class EditAttendanceViewModel
public int Id { get; set; }
[BindRequired]
public Guid RequestKey { get; set; } = Guid.NewGuid();
[Required, StringLength(24)]
public string OriginalRowVersion { get; set; } = "";
public AttendanceStatus Status { get; set; }
public decimal DayFraction { get; set; }
public decimal OvertimeHours { get; set; }
public string Notes { get; set; } = "";
[Required, StringLength(1000)]
public string Reason { get; set; } = "";
// ViewModels\Workers\EditWorkerViewModel.cs
public class EditWorkerViewModel
public int Id { get; set; }
[StringLength(24)]
public string OriginalRowVersion { get; set; } = "";
[Required, StringLength(160)]
public string Name { get; set; } = "";
public bool IsActive { get; set; } = true;
public string Notes { get; set; } = "";
public string Phone { get; set; } = "";
public decimal WeeklyWage { get; set; }
public decimal OvertimeRate { get; set; }
public DateOnly StartDate { get; set; } = BusinessClock.Today;
// ViewModels\Workers\RecordAttendanceViewModel.cs
public class RecordAttendanceViewModel
public Guid RequestKey { get; set; } = Guid.NewGuid();
public DateOnly Date { get; set; } = BusinessClock.Today;
public string Notes { get; set; } = "";
public int WorkerId { get; set; }
public AttendanceStatus AttendanceStatus { get; set; }
public decimal DayFraction { get; set; } = 1;
public decimal OvertimeHours { get; set; }
// ViewModels\Workers\WorkerAccountViewModel.cs
public class WorkerAccountViewModel
public Worker Worker { get; set; } = null!;
public decimal AdvanceBalance { get; set; }
public List<Attendance> Attendance { get; set; } = [];
public List<WorkerAdvance> Advances { get; set; } = [];
public List<PayrollLine> Payroll { get; set; } = [];
// ViewModels\Workers\WorkerSummaryViewModel.cs
public class WorkerSummaryViewModel
public Worker Worker { get; set; } = null!;
public AttendanceStatus? TodayStatus { get; set; }
public decimal AdvanceBalance { get; set; }
```

## Verification plan
Compile all Razor views, run the existing isolated-database self-test suite and HTTP workflow scripts, compare preserved form contracts/backend hashes, render authenticated pages in desktop/mobile browsers if available, inspect overflow, RTL, active navigation, dialogs, calculations and console errors. Report any unverified page/state explicitly.