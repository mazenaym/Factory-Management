# Material stock workflow — 2026-10-23

## Result

Operators select **material + quantity** from combined inventory for sorting, crusher/granulator production and sales. Multiple incoming orders and production receipts for the same material are consumed automatically. Incoming orders retain all lines, quantities, supplier information and costs.

Internal receipt/cost layers, inventory transactions, operation inputs, source ancestry and sale allocations remain in the existing schema. They support exact valuation, reversals and historical reports; operators do not choose them. This change needs **no migration, balance reset, backfill or historical rewrite**. Existing data becomes a material balance through the unified read query.

## Ten-part implementation map

| Scope | Implementation |
| --- | --- |
| 1. Material quantity contract | Transformation forms post `Inputs[i].ItemId` and `Quantity`; sales post material lines. Duplicate transformation materials are rejected; multiple sales lines share one checked balance. |
| 2. Cost and origin preservation | Internal FIFO by receipt date then ID; actual consumed quantities/costs are recorded and ancestry propagates using the automatically expanded inputs. No moving-average valuation or historical recosting is introduced. |
| 3. Shared balances and withdrawals | `MaterialStockQuery.Balances` supplies inventory, operation choices, dashboard and inventory reports. `InventoryService.ConsumeItem` checks total eligible available KG and consumes it inside the existing serializable transaction and global posting lock. Tracked deductions from earlier lines are included. |
| 4. Incoming and opening stock | Existing receipt services and document records are retained. Incoming line quantities accumulate into the material balance. Seed demonstrations now use material-based operations. |
| 5. Sorting and production | Material-based inputs expand into actual FIFO consumption evidence before output receipt creation. Mass balance, sellable/discarded waste policy, direct costs and exact six-decimal cost distribution remain unchanged. |
| 6. Sales | Manual allocation controls and JavaScript are removed. MVC cannot bind injected `Allocations`; automatic material consumption stores historical COGS and unit cost snapshots. |
| 7. Inventory, operations and navigation | Combined material rows, a material movement page and material operation cards replace the daily batch workbench. Entry links from historical incoming/output pages target `itemId`. Old bookmarked `batchId` GET links resolve to the material; unknown source links return 404. |
| 8. Cancellation and correction | Existing audited stock/ledger reversal logic is retained. Automatic consumption is reversed to the original cost sources. Sale and unused-operation/receipt reversal are tested. The existing later-movement dependency guard remains intentionally conservative, including after a later movement is reversed; the error explains the quantity/cost dependency. No silent historical recosting or unaudited quantity editing is added. |
| 9. Reports, expense evidence and traceability | Inventory reports show material quantity, value and average carrying cost, grouped by material ID (never name alone). Historical profitability/source reports retain exact allocations. Expense entry/review links directly to the operation, without a batch selector; existing historical optional source evidence remains stored. Transformation cost displays aggregate actual inputs/outputs by material; detailed source audit remains expandable. |
| 10. Existing data and verification | No entity/schema changes. Tests reconcile all persisted quantity/cost balances to immutable movements. Full prior finance/payroll/production regressions and new material tests run in disposable databases. |

## Main files

- `Services/InventoryService.cs`: shared material FIFO consumption.
- `Services/MaterialStockQuery.cs`: authoritative combined read projection from existing balances.
- `Services/MaterialTransformationService.cs`: automatic input expansion, exact costing and source attribution.
- `Services/SalesService.cs`: shared automatic consumption and COGS snapshots.
- `Services/WorkbenchReadService.cs`, `DashboardService.cs`, `ReportService.cs`, `DocumentReadService.cs`.
- `Controllers/InventoryController.cs`: combined list, material movements and finance-authorized quantity-only availability JSON.
- `Controllers/OperationsController.cs`, `SortingController.cs`, `ProductionController.cs`, `SalesController.cs`, `ExpensesController.cs`.
- `ViewModels/Inventory/MaterialStockViewModel.cs`, `ViewModels/Production/MaterialWorkbenchViewModel.cs`, input/sale/expense form view models.
- `Views/Inventory/Index.cshtml`, `Material.cshtml`, `Details.cshtml`, `OpeningDetails.cshtml`, `Views/Operations/Index.cshtml`, sorting/production/sale forms, source/output/cost partials and navigation.
- `wwwroot/js/workflow.js`: indexed material rows, combined quantity validation, selected-date availability refresh, request ordering and unchanged monetary/mass calculations.

## Compatibility and operating rules

- Material identity is its ID; equal names or different stages do not merge. Select labels include name, stage and code.
- Inventory lists current remaining stock. A dated posting may use only current unconsumed quantities received on or before its date. The availability endpoint and posting use this same receipt-date rule; they do not reconstruct historical period closing.
- Archived materials remain visible in inventory/history but cannot supply new operations. All balance and posting permissions are preserved; employee inventory views omit financial values and the JSON endpoint exposes only item ID/quantity to finance roles.
- Old stored documents, original allocations and source reports remain readable. Internal legacy batch-based service callers are kept for historical regression coverage; `[BindNever]` prevents web forms from selecting batch IDs or manual sales allocations.
- Refresh previously opened input forms after restarting the application, because new transformation submissions use `ItemId`.
- Financial requests still use request fingerprints and the original transaction boundary. Failed or duplicate requests cannot partially update stock, costs, supplier/customer balances or payments.
- The existing user changes in the working tree were preserved. Authentication, payroll and unrelated accounting business logic were not redesigned.

## Executed verification

| Check | Result |
| --- | --- |
| `dotnet build --no-restore` | Success, zero warnings/errors |
| `dotnet run --no-build -- --self-test` with a LocalDB connection override | **1,180 passed**, including **69 new material stock checks** |
| `python scripts/verify-material-stock-http.py` | **94 passed** against real MVC routes and SQL postings |
| Same HTTP harness with `MATERIAL_STOCK_BROWSER=1` | **40 browser checks passed** in headless Edge with Playwright; desktop 1366 and mobile 390 pixels |
| `node --experimental-vm-modules scripts/verify-decimal-workflow.cjs` | Passed with formatter present and dynamically loaded; purchase totals, payment remainder and full-precision decimal handling |
| `git diff --check` | Passed |

Database tests cover incoming aggregation; date eligibility; zero balances; FIFO across two receipts; sorting with good/sellable/discarded outputs; direct cost conservation; unchanged source traceability; request replay/tampering; overdraw and duplicate material rollback; crusher and granulator stages; partial sale COGS; reversal and dependency guards; multiple sales lines; future receipts; concurrent sale/sorting; archived materials; material movement/search; and quantity/cost reconciliation.

The HTTP suite posts two actual incoming orders, sorts across them, produces two crusher outputs and granulates across those outputs, sells by material and reverses the sale. It also tests malicious legacy input, ignored injected sales allocations, date errors, all relevant reports/detail pages and Admin/Owner/Employee/anonymous access. All resulting stock balances reconcile to SQL movement sums.

Browser checks cover the actual material controls, row creation/removal and binding, duplicate material and combined overdraw errors, changing-date revalidation, sale totals, absent manual allocation UI, responsive page width and no JavaScript errors. Existing decimal focus behavior requires the browser harness to focus a numeric field before replacing its value; the harness follows the same convention as the pre-existing browser tests.

Two old report tests expected obsolete fixed-decimal display strings or unrounded displayed fractional values. Their presentation expectations now use the existing `ToDisplayNumber` helper; exact database/COGS assertions remain unchanged.

## Evidence and repeat commands

- `verification/database.log`: full database test output.
- `verification/http-and-browser.log`: real HTTP and browser results plus successful temporary-database cleanup.
- `previews/`: eight desktop/mobile screenshots of inventory, operations, sorting and sales, visually reviewed.

PowerShell, from the project root:

```powershell
$env:ConnectionStrings__Factory='Server=(localdb)\MSSQLLocalDB;Database=PlasticFactory;Trusted_Connection=True;MultipleActiveResultSets=False;TrustServerCertificate=True'
dotnet build
dotnet run --no-build -- --self-test
python scripts/verify-material-stock-http.py
# For browser checks, expose the installed Playwright package directory through NODE_PATH:
$env:NODE_PATH='<node_modules directory containing playwright>'
$env:MATERIAL_STOCK_BROWSER='1'
python scripts/verify-material-stock-http.py
node --experimental-vm-modules scripts/verify-decimal-workflow.cjs
```

The test runners create uniquely named disposable databases and remove them in `finally`. No application database was migrated or posted into during this work. Restart the existing application process to load the compiled changes.
