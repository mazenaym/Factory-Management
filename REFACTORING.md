# Structural refactor

One MVC project is retained. Existing normalized tables and posting rules are preserved.

## Entity map

- `Domain.cs`: `ApplicationUser` → `Models/Identity/ApplicationUser.cs`
- `Domain.cs`: `AuditedEntity` → `Models/Common/AuditedEntity.cs`
- `Domain.cs`: `MaterialStage` → `Models/Common/Enums/MaterialStage.cs`
- `Domain.cs`: `PartyKind` → `Models/Common/Enums/PartyKind.cs`
- `Domain.cs`: `DocumentKind` → `Models/Common/Enums/DocumentKind.cs`
- `Domain.cs`: `DocumentStatus` → `Models/Common/Enums/DocumentStatus.cs`
- `Domain.cs`: `PaymentMethod` → `Models/Common/Enums/PaymentMethod.cs`
- `Domain.cs`: `ChequeStatus` → `Models/Common/Enums/ChequeStatus.cs`
- `Domain.cs`: `PayrollStatus` → `Models/Common/Enums/PayrollStatus.cs`
- `Domain.cs`: `AttendanceStatus` → `Models/Common/Enums/AttendanceStatus.cs`
- `Domain.cs`: `Item` → `Models/Catalog/Item.cs`
- `Domain.cs`: `Party` → `Models/Parties/Party.cs`
- `Domain.cs`: `ProductionStage` → `Models/Catalog/ProductionStage.cs`
- `Domain.cs`: `MaterialDocument` → `Models/Documents/MaterialDocument.cs`
- `Domain.cs`: `MaterialDocumentLine` → `Models/Documents/MaterialDocumentLine.cs`
- `Domain.cs`: `InventoryBatch` → `Models/Inventory/InventoryBatch.cs`
- `Domain.cs`: `InventoryTransaction` → `Models/Inventory/InventoryTransaction.cs`
- `Domain.cs`: `TransformationInput` → `Models/Production/TransformationInput.cs`
- `Domain.cs`: `BatchLineage` → `Models/Inventory/BatchLineage.cs`
- `Domain.cs`: `BatchOrigin` → `Models/Inventory/BatchOrigin.cs`
- `Domain.cs`: `SalesBatchAllocation` → `Models/Sales/SalesBatchAllocation.cs`
- `Domain.cs`: `LedgerEntry` → `Models/Finance/LedgerEntry.cs`
- `Domain.cs`: `PartyPayment` → `Models/Finance/PartyPayment.cs`
- `Domain.cs`: `ExpenseCategory` → `Models/Finance/ExpenseCategory.cs`
- `Domain.cs`: `Expense` → `Models/Finance/Expense.cs`
- `Domain.cs`: `Worker` → `Models/Workers/Worker.cs`
- `Domain.cs`: `Attendance` → `Models/Workers/Attendance.cs`
- `Domain.cs`: `WorkerAdvance` → `Models/Workers/WorkerAdvance.cs`
- `Domain.cs`: `Payroll` → `Models/Workers/Payroll.cs`
- `Domain.cs`: `PayrollLine` → `Models/Workers/PayrollLine.cs`
- `Domain.cs`: `AdvanceDeduction` → `Models/Workers/AdvanceDeduction.cs`
- `Domain.cs`: `Cheque` → `Models/Finance/Cheque.cs`
- `Domain.cs`: `SavingAssociation` → `Models/Associations/SavingAssociation.cs`
- `Domain.cs`: `AssociationInstallment` → `Models/Associations/AssociationInstallment.cs`
- `Domain.cs`: `AssociationPayment` → `Models/Associations/AssociationPayment.cs`

Controllers, services and view models are split into one-class files. Generic external forms and type-switch controllers have been replaced with explicit feature endpoints. The shared MaterialDocument/MaterialDocumentLine and Party tables remain internal persistence concepts so the refactor does not rewrite historical stock or ledger data.

Original SQL table names and foreign keys are preserved. The structural refactor produced no pending model changes. The separate PreserveExpenseNotes migration adds the expense notes field without dropping or renaming tables.

