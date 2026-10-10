# TASK-046 — Accurate production cost allocation

Implemented and verified **8 October 2026, Africa/Cairo**, for the existing manual incremental direct-cost workflow. The policy-dependent portions listed below remain blocked; no overhead or replacement sellable-waste valuation policy was implemented. Scope stops after TASK-046.

## Existing behavior reused

The single-project ASP.NET Core MVC architecture remains intact. `SortingService` and `ProductionService` use the existing `MaterialTransformationService`, which posts through `PostingService.Idempotent` inside a serializable SQL transaction and the shared `FactoryPosting` application lock.

Each selected input keeps its identity, consumed KG and cost in `TransformationInput`. `InventoryService.Consume` takes the actual proportion of the batch's **remaining** cost; final consumption takes the residual. It never looks up a market or latest purchase price. A transformation's input costs already contain eligible direct costs added in preceding operations.

Only the newly entered costs on the current operation are added:

```text
New direct cost = Money(InputKg * CostPerKg + OtherDirectCost)
Total carried cost = sum(saved consumed input costs) + new direct cost
Total carried cost = sum(output batches' OriginalCost)
```

The current supported workflow has no separate exceptional-loss expense posting. Discarded waste creates no stock batch or remaining value; its cost is absorbed by cost-bearing inventory outputs. Sellable waste is an independent catalog/output batch and continues to receive cost by output KG under the existing algorithm. The same six-decimal stock allocation behavior applies to new and existing flows; this task does not approve a different waste valuation policy.

Configured production stages remain flexible. A batch can go through sorting → crusher → granulator, start from opening WIP, or take another valid configured path. No stage order or recipe restriction was introduced.

Source ancestry continues to use saved input-weight proportions, with roots ordered by source batch ID for residual allocation. Immediate `BatchLineage.Method = Proportional` is retained; its meaning is **estimated output ancestry**, not physically verified origin. Different source unit costs affect consumed material cost, not ancestry KG weighting. Input identities/consumed weights are recorded facts; their attributed shares of output after mixing/loss are estimates. Production/sorting forms, batch/workbench and sale-source screens now say this explicitly.

## Changes made

1. **Deterministic cent-level document totals for new postings.** Previously every output line independently rounded its six-decimal inventory cost to cents. With 0.01 EGP split across three equal outputs, all three displayed line totals became 0.00 while the document total was 0.01. New postings allocate the rounded document total at two decimal places using the existing residual allocator. The final submitted output receives the cent residual; its actual inventory cost remains the six-decimal allocation. No adjustment is written to stock or an expense ledger to reconcile display precision.
2. **Cost conservation guard.** The engine checks that six-decimal output allocations sum to consumed input costs plus newly added direct cost before creating output batches.
3. **Safe new-direct-cost bounds.** The rate must be nonnegative, at most 999,999,999 and have at most four decimal places. The rounded total newly added direct cost passes the existing money validation (0–999,999,999 EGP). Extreme rates/totals are rejected before stock mutation instead of overflowing the calculation or database precision. OtherDirectCost retains its existing two-decimal validation.
4. **Historical operation breakdown.** Sorting/production details show each input's saved consumed KG, derived consumed unit cost and consumed cost, new direct cost, exact total, each output's original allocated cost, zero/nonzero reconciliation difference, and the difference between the cent document total and six-decimal stock cost. All values come from persisted posting evidence; current availability and market prices do not reconstruct old costs.
5. **Legacy visibility without rewriting.** A historical mismatch between rounded line totals and the document total is shown for review. Historical lines, batch costs and movements remain unchanged. Cancelled operations show their original breakdown with a clear reversal notice.
6. **Incremental-cost instructions.** Forms state that previous-stage costs are already carried, only current eligible new costs should be entered, and the same cost should not be entered in both CostPerKg and OtherDirectCost. Factory overhead is not imported automatically.

## Independent expected examples verified against SQL

| Scenario | Expected evidence |
| --- | --- |
| September purchase A: 1,000 KG / 5,000 EGP; October opening B: 1,000 KG / 9,000 EGP | Sorting consumes both at their own costs and creates 2,000 KG / 14,000 EGP. Each input retains its ID, 1,000 KG and consumed cost. Output ancestry attributes 1,000 KG to each root, regardless of price. |
| Crusher adds 1,000 EGP; granulator adds 1,000 EGP | Output costs become 15,000 and 16,000 EGP. The second stage consumes 15,000 and adds only its new 1,000. Request replay does not add cost twice. |
| Opening raw: 1,000 KG / 9,000 EGP; process 400 KG plus 100 EGP new cost | 600 KG / 5,400 EGP remain; output cost is 3,600 + 100 = 3,700 EGP. A configured alternative stage can produce finished stock directly. |
| Sorting adds 20, crushing 30, granulation 50 to a 1,000 EGP input | Stage output costs are 1,020 → 1,050 → 1,100 EGP; sorting cost is inherited exactly once. |
| Unequal inputs: 100 KG / 500 EGP and 300 KG / 2,700 EGP; direct cost 200; outputs 300 KG good + 40 KG sellable waste; discard 60 KG | Existing output-weight algorithm allocates 3,000 EGP to good output and 400 to sellable waste. No discarded-stock batch/value exists. Estimated ancestry of good output from the first root is 75 KG. This checks unchanged behavior, not approval of a replacement waste policy. |
| 3 KG / 0.01 EGP split into three 1 KG outputs | Stock costs: 0.003333, 0.003333, 0.003334; new displayed line totals: 0.00, 0.00, 0.01. Both precision levels conserve their respective total. |
| 7 KG / 1 EGP processed in seven partial runs with fractional output splits | First six input consumptions cost 0.142857 each; final consumption costs 0.142858. All output costs sum to exactly 1; input remaining cost ends at zero. |

## Historical immutability, reversals and rollback

New purchases at 99 EGP/KG and later production rates leave earlier input snapshots, document costs, original and remaining output costs unchanged. There is no posted-operation edit or automatic revaluation added here.

Existing cancellation adds exact reversing stock movements and marks the document cancelled, retaining input costs, original output costs, lineage and reasons. It restores fractional input cost exactly when reversal is permitted. Any subsequent output movement history blocks cancellation, as before. Repeated cancellation cannot subtract twice. Reversing an unused operation and posting a separate corrected operation is the supported correction route. Late-cost adjustments to already consumed/sold stock and historical period restatement are not implemented.

Database tests cover a later input shortage after the first input has been consumed in memory, missing origin data, and an injected SQL constraint failure on the **second output batch**. In that database-fault case the first output receipt and input updates have already been saved inside the transaction. Failure restores documents, batch balances/costs, receipts, operation inputs, lineage, roots, financial effects and request registry to the pre-operation snapshot. The unconsumed request key can subsequently post a corrected/recovered operation. The temporary test constraint is removed in a finally block in the disposable test database.

Concurrent sorting and production attempt to consume 80 KG each from the same 100 KG / 500 EGP input. Exactly one succeeds, leaving 20 KG / 100 EGP, with one output valued at 400 material cost + 7 new direct cost = 407 EGP.

## Exact remaining decision blockers

| Dependent portion stopped | Decision needed before implementation |
| --- | --- |
| Automatically capitalize or allocate general factory expenses, including periods without production | Approve eligible expense classes, capitalization versus period recognition, allocation driver, target batches/stages, period/capacity/idle-time treatment and residual handling. No driver or allocation default was selected. |
| Import direct `Expense` records into production or deduplicate the same underlying bill across manual entries | TASK-045 must establish expense eligibility, target/link identity, whether an amount is already represented by CostPerKg/OtherDirectCost or a preceding stage, and reversal/reclassification treatment. Request replay and inherited-stage costs are protected, but current aggregate manual fields do not identify a bill. Re-entering the same real expense under different operations/keys cannot be automatically detected without this evidence. |
| Change sellable-waste valuation | Approve its joint-cost/recoverable-value/other valuation basis, effect on good-output cost, rounding, effective date and treatment of prior postings. Current valuation remains unchanged. |
| Post full-loss operations or exceptional losses outside inventory | Approve recognition and correction rules and where loss cost is recorded. Existing all-discarded/no-output rejection remains; no exceptional-loss account or policy was invented. |
| Add late costs after consumption/sale or restate historical periods | Approve adjustment versus restatement, sold/unsold cost treatment, effective dates and closed-period controls. Safe existing reversals remain available only when downstream history permits. |

The user's TASK-046 instruction approves retaining proportional **estimated** ancestry when exact attribution is unavailable. Measured per-output attribution is not added. None of these blockers prevents the verified carried-material plus manually entered new-direct-cost flow.

## Verification and migrations

| Command | Result |
| --- | --- |
| `dotnet build --nologo` | Passed, 0 warnings, 0 errors, including Razor compilation. |
| `./scripts/test.ps1` | Actual SQL-backed project runner passed **717 checks**. Includes all existing suites, TASK-044, the new production suite, and quantity **and cost** reconciliation for every fixture batch. GUID-named database removed. |
| `python scripts/verify-production-cost-http.py` | **37 HTTP checks passed** against the real MVC application on a separate disposable LocalDB database: mixed-stage posting, historical cost views, stage replay, rounding, old-mismatch visibility, estimated-source labels, RTL markup and anonymous finance protection. Database removed and server stopped. |
| `dotnet ef migrations has-pending-model-changes --no-build` | No model changes since the last migration. |

**No migration added or required.** No entity fields, persisted cost policy, old operation costs or applied application schema were changed. The new view model is a read model, not an EF entity. Existing historical cent mismatches are deliberately preserved. Only new operation line display totals receive the corrected residual. Verification did not write the application database. The HTTP script requires Python 3, `sqlcmd`, LocalDB and a built Debug/net10.0 app on Windows. HTTP/render checks do not constitute pixel-level browser/JavaScript QA.

## Changed files

| Files | Purpose |
| --- | --- |
| `Services/MaterialTransformationService.cs` | New-posting cent reconciliation, stock-allocation guard and direct-cost bounds. Existing material/waste cost and ancestry algorithms reused. |
| `ViewModels/Production/TransformationCostViewModel.cs` (new) | Read historical input, direct, output and rounding differences. |
| `Controllers/ProductionController.cs`, `Controllers/SortingController.cs` | Supply the historical breakdown from existing document/batch reads. |
| `Views/Shared/_TransformationCosts.cshtml` (new), `Views/Production/Details.cshtml`, `Views/Sorting/Details.cshtml` | Cost reconciliation, persisted input/output evidence and visible legacy differences. |
| `Views/Production/Create.cshtml`, `Views/Sorting/Create.cshtml` | New-cost-only instructions and estimated ancestry. |
| `Views/Inventory/Details.cshtml`, `Views/Operations/Index.cshtml`, `Views/Sales/_SaleSources.cshtml` | Explicit estimated-source wording. |
| `Tests/Integration/ProductionCostAllocationTests.cs` (new), `Tests/Integration/FactoryFlowTests.cs` | Database-backed acceptance scenarios; global batch cost-ledger reconciliation. |
| `scripts/verify-production-cost-http.py` (new) | Reproducible MVC/SQL verification on disposable LocalDB. |
| `README.md`, `IMPLEMENTATION.md`, `PROJECT_AUDIT.md`, `docs/TASK-046.md` (new) | Current scope, verification, blocked decisions and manual checks. |

## Manual verification

1. On a test database, record the two known batches from the 5/9 EGP example. Sort them together and open sorting details: input costs must be 5,000 and 9,000; total output cost must be 14,000 with zero stock-cost difference.
2. Crush with 1,000 EGP newly added cost, then granulate with another 1,000. Verify the saved breakdown shows 14,000 + 1,000 = 15,000 and 15,000 + 1,000 = 16,000. Leave previous-stage costs out of the new-cost fields.
3. Process only 400 KG from 1,000 KG / 9,000 EGP and inspect remaining stock: 600 KG / 5,400 EGP. Use a configured alternative stage to confirm there is no forced full-stage chain.
4. Add separate good and sellable-waste outputs plus discarded KG, satisfying mass balance. Inspect original output cost and zero reconciliation difference; discarded waste must not create a stock batch. Confirm source estimates are labelled as estimates.
5. Post the 0.01 EGP three-output example and inspect six-decimal stock costs versus the cent line totals. Retry the same request: it should return the same operation. A new market-priced purchase must leave old cost evidence unchanged.
6. Reverse an unused operation with a reason and inspect signed quantity/cost reversals and original evidence. Try reversing one whose output was consumed: it must fail. Negative/extreme direct rates and insufficient stock must fail without partial posting.

STOP after TASK-046. No TASK-045 classification, TASK-047 COGS reporting, TASK-048 profitability or broader TASK-049 accounting release implementation is included.
