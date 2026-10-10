# Decimal UI formatting

DecimalFormatting.ToDisplayNumber uses the current culture and at most two decimal places, suppressing trailing fractional zeros, retaining existing grouping. Reports call the same helper only when building display strings. Models, DTOs, database precision and calculations are unchanged.

DecimalInputTagHelper marks decimal numeric inputs with their full MVC value and a separate invariant display value with at most two decimal places. decimal-format.js displays the clean value, restores precision on focus and submission, and keeps edited precision. Workflow previews read the precise value and format only the result. Without JavaScript the original precise value remains intact. Existing limits and steps remain unchanged.

## Files changed

- `Views/Accounts/Index.cshtml`
- `Views/Associations/Delete.cshtml`
- `Views/Associations/EditInstallment.cshtml`
- `Views/Associations/Index.cshtml`
- `Views/Associations/Trash.cshtml`
- `Views/Associations/_AssociationManagement.cshtml`
- `Views/Attendance/Day.cshtml`
- `Views/Attendance/Edit.cshtml`
- `Views/Cheques/_ChequeManagement.cshtml`
- `Views/Expenses/Details.cshtml`
- `Views/Expenses/Review.cshtml`
- `Views/Expenses/_TreatmentFields.cshtml`
- `Views/FinancialCorrections/Reverse.cshtml`
- `Views/Home/Index.cshtml`
- `Views/Inventory/Details.cshtml`
- `Views/Inventory/Index.cshtml`
- `Views/Inventory/OpeningDetails.cshtml`
- `Views/Operations/Index.cshtml`
- `Views/Payroll/Details.cshtml`
- `Views/Payroll/Index.cshtml`
- `Views/Production/Create.cshtml`
- `Views/Production/Details.cshtml`
- `Views/Purchases/Details.cshtml`
- `Views/Reports/Profitability.cshtml`
- `Views/Sales/Create.cshtml`
- `Views/Sales/Details.cshtml`
- `Views/Sales/_SaleSources.cshtml`
- `Views/Shared/_BatchOutputs.cshtml`
- `Views/Shared/_DocumentLines.cshtml`
- `Views/Shared/_DocumentList.cshtml`
- `Views/Shared/_PartyAccount.cshtml`
- `Views/Shared/_SaleCostSummary.cshtml`
- `Views/Shared/_TransformationCosts.cshtml`
- `Views/Sorting/Create.cshtml`
- `Views/Sorting/Details.cshtml`
- `Views/Workers/Details.cshtml`
- `Views/Workers/Index.cshtml`
- `Services/ReportService.cs`
- `Services/ProfitabilityReportService.cs`
- `Helpers/DecimalFormatting.cs`
- `Helpers/DecimalInputTagHelper.cs`
- `Views/_ViewImports.cshtml`
- `wwwroot/js/decimal-format.js`
- `Views/Shared/_Layout.cshtml`
- `wwwroot/js/workflow.js`
- `wwwroot/js/opening-inventory.js`
- `wwwroot/js/associations.js`
- `docs/DECIMAL-FORMATTING.md`

## Verification

- Project build succeeded with zero warnings/errors, using a separate output directory because the running application locks its executable.
- JavaScript checks passed for requested display examples, full precision preview inputs, unchanged and edited submissions, FormData, and form reset.
- Existing UI migration contract script fails against its old baseline at Controllers/FactoryController.cs, which this task did not change. It is not a decimal formatting test.

Updated rule: 200.000000 → 200; 1250.500000 → 1,250.5; 17.929824 → 17.93. Formatting applies only to presentation.
