# TASK-047 — Cost of goods sold

Implemented and verified **8 October 2026, Africa/Cairo**. Scope stops after TASK-047; the single ASP.NET Core MVC project remains intact.

## Cost contract and behavior

The existing SalesService already persisted each selected batch, consumed KG and historical allocated Cost. InventoryService consumes the actual proportion of RemainingCost, truncating partial consumption to six decimals and taking the entire residual on final consumption. This implementation reuses that mechanism, FIFO by effective batch Date then ID, and existing manual allocations. It does not look up current purchase or market prices.

Each new allocation additionally stores `UnitCost = truncate(Cost / Quantity, 6)`. This is the effective unit cost of the saved allocation, including its final-consumption residual. **Cost is authoritative:** multiplying a rounded UnitCost by Quantity is not a replacement for the saved Cost. UnitCost uses decimal(21,6), supporting the existing decimal(18,6) cost range divided by the minimum 0.001 KG quantity, including very small production outputs carrying substantial cost.

Finance-authorized sale details and sale reports display:

- Revenue from posted sale line totals.
- COGS from the sum of persisted allocation Cost.
- Gross profit = revenue − COGS, including negative gross profit.
- Gross margin = gross profit ÷ revenue × 100; undefined at zero revenue, displayed as a dash.

Revenue retains its existing cent precision. COGS and gross profit display six decimals so rounding does not hide cost reconciliation. Margin displays two decimals. Sale details show the original full document; a collapsible allocation table shows saved batch, quantity, UnitCost and Cost. The ordinary sale entry screen is unchanged.

Sale reports honor inclusive document dates, customer, document-number search and material filters. Material filtering aggregates only matching sale lines, including repeated item lines, and distinguishes item IDs with identical names. Summary totals cover all matching results, independently of the 50-row page. Rows sort by sale date descending then ID descending. Aggregate margin uses aggregate revenue and COGS, not the average of individual percentages. Detail links allow inspection of the original complete invoice.

Posting keeps the existing serializable transaction, shared FactoryPosting SQL application lock, request fingerprint and rowversion safeguards. Failed postings roll back allocations, movements, balances, customer debt and request registry together. Retries cannot duplicate consumption. No additional consumption engine, cost ledger, purchase invoice or financial expense was introduced.

Cancellation keeps original allocations and exactly restores the sold quantity and saved cost once. Existing output-dependency guards remain intact. A sale can be reversed safely after production consumed the unsold remainder: only the sold portion returns, and the later production costs stay unchanged. Cancelled details label their original amounts as audit history. Current sale reports exclude cancelled documents by their **present status**, preserving existing behavior. They explicitly do not claim to reconstruct historical closing periods or recognize cancellation in a separately effective-dated period.

## Migration and deployment

New migration: `20261008133911_SaleAllocationUnitCost` (plus generated designer and model snapshot).

1. Reject nonpositive historical allocation quantities or negative historical costs.
2. Reject every historical sale line whose allocations do not sum to its quantity, including cancelled sales.
3. Add nullable decimal(21,6) UnitCost, backfill from saved Cost/Quantity with truncation, then make it required. No zero default or current-price lookup is used.

Existing batch balances, stock movements, allocation IDs/quantities/costs and audit timestamps/users are preserved. SQL Server advances allocation rowversions during the backfill; deploy with posting stopped so old tracked allocation versions are not retained across the upgrade. Downgrade removes only UnitCost; original Cost/Quantity evidence survives. The old application must be used with the downgraded schema because the new application requires the column.

The actual preceding migration is `20261008115208_InitialCreate`; the upgrade test migrates through the repository's real chain to that point before inserting legacy allocations without UnitCost. It then verifies upgrade, downgrade, invalid-evidence rejection and successful retry after repairing the fixture evidence. Fresh database migration is exercised by the full runner and HTTP harness.

Before deployment, back up the application database, inspect its applied migration history, and rehearse against a copy. If the guard rejects historical records, investigate their original evidence; do not silently recreate allocations or replace missing costs with zero/current prices. Apply the migration with `dotnet ef database update` after review. **No application database was migrated or changed during this task.**

## Executed verification

| Command | Result |
| --- | --- |
| `dotnet build --nologo` | Passed; zero warnings, zero errors. |
| `./scripts/test.ps1` | Passed; **805 executed SQL-backed checks** using the actual in-project runner. |
| `python scripts/verify-sales-cogs-http.py` | Passed; **26 real MVC/SQL HTTP checks**. |
| `dotnet ef migrations has-pending-model-changes --no-build` | No pending model changes. |

All verification used GUID-named disposable LocalDB databases; cleanup completed. The upgrade fixture also creates and deletes its own `PlasticFactory_CogsUpgrade_<GUID>` database. `dotnet test` was not substituted for the actual runner.

Focused scenarios verified independently:

- A: 100 KG / 1,000 EGP; B: 100 KG / 1,200 EGP. Sell 150 KG at 15: revenue 2,250, COGS 1,600, gross profit 650, margin 28.89%; B retains 50 KG / 600 EGP.
- Later monthly sales of 20 and 30 KG cost 240 and 360. Across three months COGS is 2,200, remaining value zero. A later purchase at 99 EGP/KG does not change saved allocation costs or unit snapshots. A purchase-only month has zero sale COGS.
- FIFO effective date takes precedence over insertion order, equal-date batches use ID, and future batches cannot be consumed. Manual selection uses selected historical cost; wrong material, future batch, duplicate batch and quantity mismatch are rejected.
- Repeated sale lines independently persist correct allocations. Three one-KG sales from 3 KG / 10 EGP cost 3.333333, 3.333333 and 3.333334, totaling exactly 10.
- Zero-cost/zero-revenue sales show undefined margin; sale price 5 against cost 10 yields gross profit −5 and margin −100%.
- Mixed-material invoices and 52 filtered invoices across pages reconcile complete totals and matching-line costs; duplicate material names do not merge IDs.
- Replay with the same key returns the original sale; a changed payload is rejected. Concurrent 75 KG sales against 100 KG stock have only one winner, retaining 25 KG / 275 EGP. Concurrent same-key submissions consume only once.
- An overpayment rejection after stock/document/customer debt have been saved rolls back all effects; a corrected retry can reuse the failed request key.
- Sale reversal after the remainder enters production restores only the sold cost. Later production and subsequent sale costs remain intact; dependent production reversal and repeated sale cancellation are rejected. Every fixture batch reconciles quantity and cost with stock movements.
- A production output of 0.001 KG carrying 1,999,999,998 EGP can be sold, storing its 1,999,999,998,000 EGP/KG snapshot without losing the authoritative COGS.
- Legacy migration retains depleted, known-zero-cost and cancelled sales; truncation agrees with new posting. Invalid quantity and incomplete allocation evidence abort the upgrade before adding UnitCost.
- Real HTTP checks exercise CSRF-backed posting, RTL details/report rendering, saved six-decimal amounts, same-key retry, Admin/Owner access, Employee/anonymous denial, audit display after cancellation and exact stock-cost restoration.

## Changed files

| Area | Files |
| --- | --- |
| Saved allocation snapshot | `Models/Sales/SalesBatchAllocation.cs`, `Data/Configurations/SalesBatchAllocationConfiguration.cs`, `Services/SalesService.cs` |
| Detail/report calculation | `Controllers/SalesController.cs`, `Services/ReportService.cs`, `ViewModels/Sales/SaleCostSummaryViewModel.cs`, `ViewModels/Reports/ReportPageViewModel.cs` |
| Authorized RTL displays | `Views/Shared/_SaleCostSummary.cshtml`, `Views/Sales/Details.cshtml`, `Views/Reports/Index.cshtml` |
| Schema | `Data/Migrations/20261008133911_SaleAllocationUnitCost.cs`, its `.Designer.cs`, `Data/Migrations/ApplicationDbContextModelSnapshot.cs` |
| Executed tests | `Tests/Integration/SalesCogsTests.cs`, `Tests/Integration/SalesCogsMigrationTests.cs`, `Tests/Integration/FactoryFlowTests.cs`, `scripts/verify-sales-cogs-http.py` |
| Documentation | This file, `IMPLEMENTATION.md`, `PROJECT_AUDIT.md`, `README.md` |

## Manual verification steps

1. On a backed-up test copy, apply the migration and sign in as Admin or Owner.
2. Under Inventory → Opening, create two finished-item batches, each 100 KG, with total costs 1,000 and 1,200 EGP; use ascending effective dates and a material without other available stock.
3. Enter a sale of 150 KG at 15 EGP/KG, dated after both openings. Check detail amounts: revenue 2,250, COGS 1,600, gross profit 650, margin 28.89%. Expand allocation costs: 100 KG at 10 and 50 KG at 12. Check B retains 50 KG / 600 EGP.
4. Open the Sale report, filter by sale number and material, and compare totals/details. Sell 20 and then 30 KG in later months; verify original COGS stays 1,600, later costs 240/360 and B ends at zero. Ordinary entry retains its existing FIFO/manual controls.
5. In a separate fixture, cancel an eligible posted sale with a reason. Verify the original audit amounts remain, the current report excludes it, and exact KG/cost return once. Verify a dependent production reversal is refused.
6. Repeat a posted request with its original key; verify no duplicate document/stock effect. Sign in as Employee and attempt the detail/report URLs; verify denial. Anonymous access must challenge for sign-in.

## Remaining decisions and task order

General overhead allocation and any replacement sellable-waste valuation remain unapproved. Mixed-batch ancestry retains the TASK-046-authorized proportional estimate; measured attribution and source-batch profit semantics remain undecided. This task consumes existing historical carried cost without revaluing inventory or earlier operations.

TASK-044 → TASK-046 core → TASK-047 are implemented. TASK-045 expense classification remains planned and gates automatic expense capitalization and overhead integration. TASK-048 depends on approved TASK-045 treatment, carried costs/COGS, recognition periods and comparison definitions. TASK-049's broader accounting release gate follows those decisions and TASK-048; focused tests accompany completed tasks. Closed-period restatement, late costs, return rules, historical cancellation periods and actual factory net profit remain outside TASK-047. No defaults were invented for these decisions.
