# TASK-049 — Factory cross-month integration tests

Verified 8 October 2026 (Africa/Cairo). Work stops after TASK-049.

## Result

The authorized no-sellable-waste scenario passes against persisted SQL Server data. The existing single MVC project and business behavior are preserved. No production defects were exposed, so no services, controllers, views, entities or migrations changed.

| Event | Quantity | Persisted cost/value | Revenue | Realized gross profit |
| --- | ---: | ---: | ---: | ---: |
| September opening | 1,000 KG | 8,000 EGP | — | — |
| October purchase A | 1,000 KG | 5,000 EGP | — | — |
| October purchase B | 1,000 KG | 10,000 EGP | — | — |
| November inputs | 3,000 KG | 23,000 EGP | — | — |
| November direct production cost | — | 3,000 EGP | — | — |
| November finished output | 2,600 KG | 26,000 EGP, 10 EGP/KG | — | — |
| Discarded waste | 400 KG | No inventory receipt/value | — | — |
| November first sale | 1,000 KG | COGS 10,000 EGP | 14,000 EGP | 4,000 EGP |
| Remaining after first sale | 1,600 KG | 16,000 EGP | — | — |
| December second sale | 1,000 KG | COGS 10,000 EGP | 13,000 EGP | 3,000 EGP |
| Remaining after second sale | 600 KG | 6,000 EGP | — | — |

Final reconciliation: **23,000 + 3,000 = 26,000 = 20,000 COGS + 6,000 remaining inventory**. **27,000 revenue − 20,000 COGS = 7,000 realized gross profit**. All source/operation costs, sale allocations, signed stock movements and report totals are asserted from the database. November remaining inventory is asserted immediately after its sale; current reports are not used to fabricate a historical closing balance.

## Test coverage

`Tests/Integration/CrossMonthFactoryTests.cs` is registered in the actual in-project runner through `FactoryFlowTests`. Its **96 checks** cover:

- Opening stock creates one receipt without purchase, payable, payment or expense. October purchases total 15,000 independently of opening cost; unsold purchases create no October COGS.
- Full mixing consumes the three saved input costs 8,000/5,000/10,000. Discarded waste creates no valued batch; cost is carried by finished output.
- Immediate and root lineage conserve all 2,600 output KG, with literal expected proportional shares 866.666666/866.666666/866.666668. The final share receives the deterministic residual. Reports disclose proportional attribution as an accounting estimate; estimated source revenues/COGS/profit and remaining stock reconcile exactly in aggregate.
- November FIFO and December manual sale allocation preserve batch ID, consumed quantity, historical cost and unit-cost snapshot. Partial sales retain inventory value. Selling prices 14/13 change revenue without changing the saved 10 EGP/KG cost.
- Monthly and full-period reports reconcile. Purchase average 7.5 EGP/KG excludes opening stock and does not borrow a finished-stage selling price. Unpaid supplier obligations 15,000 and customer obligations 27,000 reconcile separately; cash collection is zero.
- The paid 3,000 direct-expense entry documents the already included operation cost. Replay does not add stock cost or deduct it again. A supplemental 200 period expense reduces November's recorded operating result from 4,000 to 3,800 exactly once. Supplemental shared overhead 300 remains unallocated, is disclosed and makes operating result unavailable. Both leave the primary 600 KG / 6,000 inventory intact.
- A subsequent purchase at 99 EGP/KG leaves original source costs, production inputs and both sale allocations unchanged.
- A separate partial-processing fixture consumes 400 old KG at 8 plus 100 new KG at 10, adds sorting cost 200 and carries 4,400 into sorted output. Old/new remaining values are 4,800/9,000. December crushing adds 300 to reach 4,700; processing half with granulation cost 150 creates output 2,500 and preserves WIP 2,350. Root ancestry remains 200 old / 50 new KG. Later processing of another 100 old KG consumes only 800 and leaves 500 KG / 4,000.
- A disposable SQL CHECK fault on the second output fails after the first output has been saved inside the transaction. Snapshot comparison verifies rollback of documents, inputs, batches, movements, lineage, financial records and request keys. The same key then posts successfully after removing the test-only constraint.
- Three fractional operations across October–December consume 0.003333/0.003333/0.003334 EGP from a 0.01 source; three sales conserve the full 0.01 COGS with no stranded value.
- Concurrent sale and production each request 80 of one 100 KG batch. Exactly one succeeds, only one negative movement exists, and 20 KG / 160 remain. Failed production reversal after descendant sales leaves history intact.
- All final batches reconcile quantities and values to signed stock movements, with no negative inventory or stranded zero-quantity cost. Every stage reconciles input cost plus new direct cost to receipts; every sale reconciles allocations to sale-line quantities and stock costs. Every batch's roots and immediate lineage conserve quantity and reference actual operation inputs. Across the entire supplemental fixture, original receipt costs plus production direct costs equal COGS plus remaining value.
- Every unpaid purchase/sale has exactly one matching dated party ledger obligation; opening, production and paid expenses fabricate no party debt or collection. This tests the application's party ledger, not an unimplemented double-entry general ledger.

The runner also executes all existing opening inventory, production costing, COGS, expense classification, reporting, reversal, duplicate-request, concurrent posting and migration rehearsal regressions. Focused legacy sellable-waste tests preserve existing stored behavior; their success does not approve a valuation policy.

## Executed verification and database safety

| Command | Result |
| --- | --- |
| `dotnet build --nologo` | Passed, zero warnings/errors |
| `./scripts/test.ps1` | Passed, **1,111 database checks**, including **96 TASK-049 checks**; its own build also passed with zero warnings/errors |
| `dotnet ef migrations has-pending-model-changes --no-build` | No pending model changes |
| Read-only master query after the runner | No remaining `PlasticFactory_CrossMonth_Test_*` or main `PlasticFactory_Test_*` databases |

Executed log: [.artifacts/task049-test-results.log](../.artifacts/task049-test-results.log). Expected fault-injection SQL errors occur in the log and are followed by successful rollback assertions; the runner completed with exit code zero. A blocked policy scenario is separately printed and is not counted as a passing check. No HTTP checks were rerun for this task because no runtime/UI behavior changed; earlier task HTTP results remain dated evidence rather than new TASK-049 executions.

The new fixture always replaces the supplied connection's catalog with `PlasticFactory_CrossMonth_Test_<GUID>` before migration or posting. Every concurrent scope uses that same generated test connection. Cleanup is in `finally`. This execution used the configured SQL Server Express instance, with GUID-named disposable databases only. The development/application database was not posted to, migrated, reversed or deleted. Existing tests perform their own disposable migration rehearsals.

## Changed files and migration impact

- Added `Tests/Integration/CrossMonthFactoryTests.cs`.
- Registered the fixture in `Tests/Integration/FactoryFlowTests.cs`.
- Updated `IMPLEMENTATION.md`, `PROJECT_AUDIT.md`, `README.md` and this document; saved the executed runner log under `.artifacts/`.
- **No new migration or model change. No production defect correction was necessary.** No architectural refactoring or new accounting policy was introduced.

## Remaining blocked scenarios and risks

- **Sellable-waste valuation scenario is blocked** until the owner explicitly approves a valuation policy and its expected amounts. The authorized primary scenario contains discarded waste only. Existing weight-based behavior is not treated as policy approval.
- Shared overhead allocation, additional/late capitalization, exceptional full-loss treatment and effective-dated historical closing remain unapproved. This task verifies disclosure and refusal to invent allocation; it does not claim full accrued factory net profit or closed-period balances.
- Mixed-source ancestry and source profitability are proportional estimates. Aggregate reconciliation does not establish physically measured origin or source-specific cost tracing through a mixed output.
- Existing report rules remain: inventory valuation uses current balances/receipt cohorts, document cancellation follows current status and dated expense reversals retain their separate business dates. Existing regressions cover those contracts; historical closing is a separate decision/workflow.
- Concurrency and rollback evidence applies to the current serialized SQL posting mechanism. Migration rehearsals pass against disposable fixtures, not arbitrary historical production data.

The authorized TASK-049 scenarios pass. Policy-dependent scenarios remain explicitly blocked. No work proceeds beyond TASK-049.
