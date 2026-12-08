# POST preservation register

All 41 original declarations remain unchanged. Source controls, hidden tokens, constraints, indexed names and destinations pass the read-only contract check. **No real POST action, database write or saved outcome was tested.** Inline JSON responses in browser tests are mocked.

| Original endpoint | Parameters / binding contract | Original source evidence | Current disposition |
|---|---|---|---|
| /Account/Login | LoginViewModel f | [Controllers/AccountController.cs](../../Controllers/AccountController.cs):12 | Declaration/control preservation pass; runtime outcome unverified |
| /Account/Logout |  | [Controllers/AccountController.cs](../../Controllers/AccountController.cs):26 | Declaration/control preservation pass; runtime outcome unverified |
| /Associations/Create | CreateAssociationViewModel input | [Controllers/AssociationsController.cs](../../Controllers/AssociationsController.cs):25 | Declaration/control preservation pass; runtime outcome unverified |
| /Associations/Edit | EditAssociationViewModel input | [Controllers/AssociationsController.cs](../../Controllers/AssociationsController.cs):42 | Declaration/control preservation pass; runtime outcome unverified |
| /Associations/EditInstallment | EditAssociationInstallmentViewModel input | [Controllers/AssociationsController.cs](../../Controllers/AssociationsController.cs):58 | Declaration/control preservation pass; runtime outcome unverified |
| /Associations/ConfirmDelete | DeleteAssociationViewModel input | [Controllers/AssociationsController.cs](../../Controllers/AssociationsController.cs):102 | Declaration/control preservation pass; runtime outcome unverified |
| /Associations/Restore | int id, bool installmentOnly | [Controllers/AssociationsController.cs](../../Controllers/AssociationsController.cs):126 | Declaration/control preservation pass; runtime outcome unverified |
| /Associations/PayInstallment | int id, decimal amount, DateOnly date, Guid requestKey, string? month, int page = 1 | [Controllers/AssociationsController.cs](../../Controllers/AssociationsController.cs):149 | Declaration/control preservation pass; runtime outcome unverified |
| /Attendance/Edit | EditAttendanceViewModel input | [Controllers/AttendanceController.cs](../../Controllers/AttendanceController.cs):30 | Declaration/control preservation pass; runtime outcome unverified |
| /Attendance/Create | RecordAttendanceViewModel input | [Controllers/AttendanceController.cs](../../Controllers/AttendanceController.cs):53 | Declaration/control preservation pass; runtime outcome unverified |
| /Attendance/Day | DailyAttendanceViewModel input | [Controllers/AttendanceController.cs](../../Controllers/AttendanceController.cs):75 | Declaration/control preservation pass; runtime outcome unverified |
| /Cheques/Create | CreateChequeViewModel input | [Controllers/ChequesController.cs](../../Controllers/ChequesController.cs):29 | Declaration/control preservation pass; runtime outcome unverified |
| /Cheques/ChangeStatus | int id, ChequeStatus status | [Controllers/ChequesController.cs](../../Controllers/ChequesController.cs):49 | Declaration/control preservation pass; runtime outcome unverified |
| /Customers/CreateInline | CreatePartyInlineViewModel input | [Controllers/CustomersController.cs](../../Controllers/CustomersController.cs):11 | Declaration/control preservation pass; runtime outcome unverified |
| /Customers/Edit | EditCustomerViewModel input | [Controllers/CustomersController.cs](../../Controllers/CustomersController.cs):52 | Declaration/control preservation pass; runtime outcome unverified |
| /ExpenseCategories/Edit | EditExpenseCategoryViewModel input | [Controllers/ExpenseCategoriesController.cs](../../Controllers/ExpenseCategoriesController.cs):35 | Declaration/control preservation pass; runtime outcome unverified |
| /Expenses/Create | CreateExpenseViewModel input | [Controllers/ExpensesController.cs](../../Controllers/ExpensesController.cs):22 | Declaration/control preservation pass; runtime outcome unverified |
| /Expenses/Review | ReviewExpenseViewModel input | [Controllers/ExpensesController.cs](../../Controllers/ExpensesController.cs):45 | Declaration/control preservation pass; runtime outcome unverified |
| /FinancialCorrections/Reverse | ReverseFinancialViewModel input | [Controllers/FinancialCorrectionsController.cs](../../Controllers/FinancialCorrectionsController.cs):16 | Declaration/control preservation pass; runtime outcome unverified |
| /Inventory/Opening | CreateOpeningInventoryViewModel input | [Controllers/InventoryController.cs](../../Controllers/InventoryController.cs):20 | Declaration/control preservation pass; runtime outcome unverified |
| /Inventory/ReverseOpening | int id, string reason | [Controllers/InventoryController.cs](../../Controllers/InventoryController.cs):40 | Declaration/control preservation pass; runtime outcome unverified |
| /Items/Edit | EditItemViewModel input | [Controllers/ItemsController.cs](../../Controllers/ItemsController.cs):41 | Declaration/control preservation pass; runtime outcome unverified |
| /Payments/Pay | RecordPaymentViewModel f | [Controllers/PaymentsController.cs](../../Controllers/PaymentsController.cs):18 | Declaration/control preservation pass; runtime outcome unverified |
| /Payments/CancelPayment | int id, int partyId, string reason | [Controllers/PaymentsController.cs](../../Controllers/PaymentsController.cs):28 | Declaration/control preservation pass; runtime outcome unverified |
| /Payroll/Create | CreatePayrollViewModel input | [Controllers/PayrollController.cs](../../Controllers/PayrollController.cs):18 | Declaration/control preservation pass; runtime outcome unverified |
| /Payroll/FinalizePayroll | int id | [Controllers/PayrollController.cs](../../Controllers/PayrollController.cs):33 | Declaration/control preservation pass; runtime outcome unverified |
| /Payroll/MarkPaid | int id | [Controllers/PayrollController.cs](../../Controllers/PayrollController.cs):40 | Declaration/control preservation pass; runtime outcome unverified |
| /Payroll/Adjust | int id, int payrollId, decimal amount, string reason | [Controllers/PayrollController.cs](../../Controllers/PayrollController.cs):47 | Declaration/control preservation pass; runtime outcome unverified |
| /Production/Create | CreateProductionViewModel input | [Controllers/ProductionController.cs](../../Controllers/ProductionController.cs):31 | Declaration/control preservation pass; runtime outcome unverified |
| /Production/Cancel | int id, string reason | [Controllers/ProductionController.cs](../../Controllers/ProductionController.cs):52 | Declaration/control preservation pass; runtime outcome unverified |
| /ProductionStages/Edit | EditProductionStageViewModel input | [Controllers/ProductionStagesController.cs](../../Controllers/ProductionStagesController.cs):36 | Declaration/control preservation pass; runtime outcome unverified |
| /Purchases/Create | CreatePurchaseViewModel input | [Controllers/PurchasesController.cs](../../Controllers/PurchasesController.cs):23 | Declaration/control preservation pass; runtime outcome unverified |
| /Purchases/Cancel | int id, string reason | [Controllers/PurchasesController.cs](../../Controllers/PurchasesController.cs):43 | Declaration/control preservation pass; runtime outcome unverified |
| /Sales/Create | CreateSaleViewModel input | [Controllers/SalesController.cs](../../Controllers/SalesController.cs):25 | Declaration/control preservation pass; runtime outcome unverified |
| /Sales/Cancel | int id, string reason | [Controllers/SalesController.cs](../../Controllers/SalesController.cs):51 | Declaration/control preservation pass; runtime outcome unverified |
| /Sorting/Create | CreateSortingViewModel input | [Controllers/SortingController.cs](../../Controllers/SortingController.cs):30 | Declaration/control preservation pass; runtime outcome unverified |
| /Sorting/Cancel | int id, string reason | [Controllers/SortingController.cs](../../Controllers/SortingController.cs):51 | Declaration/control preservation pass; runtime outcome unverified |
| /Suppliers/CreateInline | CreatePartyInlineViewModel input | [Controllers/SuppliersController.cs](../../Controllers/SuppliersController.cs):11 | Declaration/control preservation pass; runtime outcome unverified |
| /Suppliers/Edit | EditSupplierViewModel input | [Controllers/SuppliersController.cs](../../Controllers/SuppliersController.cs):52 | Declaration/control preservation pass; runtime outcome unverified |
| /WorkerAdvances/Create | CreateAdvanceViewModel input | [Controllers/WorkerAdvancesController.cs](../../Controllers/WorkerAdvancesController.cs):22 | Declaration/control preservation pass; runtime outcome unverified |
| /Workers/Edit | EditWorkerViewModel input | [Controllers/WorkersController.cs](../../Controllers/WorkersController.cs):58 | Declaration/control preservation pass; runtime outcome unverified |
