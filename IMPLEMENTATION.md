# Factory management implementation and costing roadmap

Planning revision: **8 October 2026, Africa/Cairo**. TASK-044, TASK-045's approved classification workflow, the authorized core of TASK-046, TASK-047 and TASK-048's clarified reporting scope are implemented; see their documents under `docs/`.

## Scope and implementation boundary

**TASK-044, TASK-045 classification, TASK-046's carried-material/manual incremental-direct-cost flow, TASK-047 COGS and TASK-048 reporting are implemented under subsequent explicit user instructions.** TASK-049's subsequently authorized no-sellable-waste cross-month scenario and supplemental tests now pass. For TASK-045 the user approved direct entries documenting costs already included in operations, with additional capitalization blocked. Unknown treatment and unallocated overhead still prevent approved operating results; whole-factory results based on classified recorded costs are available only when completeness gates permit. Policy-dependent costing and historical closing remain blocked. Preserve the single ASP.NET Core MVC project and existing controllers/services. Stop after TASK-049.

The existing application implements purchase, sorting, production, sales, opening inventory, inventory movements, party settlement and financial corrections. Cheques settle debt on cashing. Verification includes `scripts/test.ps1` and the in-project SQL runner. Latest TASK-045 verification: **1,015 project checks, 38 expense MVC/SQL HTTP checks and 52 reporting HTTP regressions**, build with zero warnings/errors and no pending model changes. Migration `20261008143052_ExpenseClassification` was rehearsed on disposable databases only; the application database was not updated.

Read [PROJECT_AUDIT.md](PROJECT_AUDIT.md) as a dated audit. The current source includes later expense replay/correction and attendance work, so its original issue statuses are not a current completion ledger. No TASK-013–TASK-043 definitions were found in the inspected planning documents; this revision does not infer their scope or status.

## Confirmed factory requirements

1. Expenses include batch-specific direct expenses and general factory expenses.
2. Each purchase batch's input weight is known before mixing.
3. Opening inventory quantities and historical costs are known.
4. Purchase batches overlap months and may be mixed during processing.
5. Finished goods can be sold partially across multiple months.
6. The owner requires actual profitability, not a comparison of monthly purchase and sale prices.

Carry cost with inventory through partial consumption and transformation, then recognize the cost of the quantity sold. Purchases in a month are not automatically that month's COGS. Unsold raw material, work in process and finished goods retain their applicable cost across month boundaries. Opening stock must use supplied historical costs, not current purchase prices. Cash receipts/payments and party debt settlement are distinct from profitability.

## Existing implementation available for reuse

| Source | Available behavior; task documents record fresh verification |
| --- | --- |
| `Services/PurchaseService.cs` | Receives measured purchase-line KG and cost, creates source batches and self-root `BatchOrigin` records; also creates supplier debt, so cannot be reused unchanged as an opening-stock transaction. |
| `Services/InventoryService.cs`, `Models/Inventory/InventoryBatch.cs` | Original/available KG and original/remaining cost; partial consumption takes a proportion of remaining cost at six decimal places, with the final consumption taking the residual. Signed quantity/cost movements accompany receipts and consumption. |
| `Services/MaterialTransformationService.cs`, `Services/Rules.cs` | Multiple inputs/outputs, mass balance, consumed input costs plus direct cost (`inputKg * CostPerKg + OtherDirectCost`), residual-preserving allocation, and persisted input/lineage/origin records. Current output cost allocation uses sellable output mass, including sellable waste; discarded waste has no stock value. |
| `Services/SalesService.cs`, `Models/Sales/SalesBatchAllocation.cs` | FIFO/manual batch selection and persisted quantity/cost/unit-cost snapshot for each sale allocation; TASK-047 verifies COGS and remaining value. |
| `Services/ExpenseService.cs`, `Services/ExpenseClassificationService.cs`, `Services/FinancialCorrectionService.cs` | Explicit category-independent treatments, documentary direct-cost links/capacity, unallocated overhead, period costs, audited legacy review, replay and signed financial reversals. Expense entries/reviews never capitalize inventory again. |
| `Services/CancellationService.cs` | Reverses stock quantity/cost and retains records with dependency guards. Material reversal movements lack their own business-effective date; reports filter on current document status. |
| `Services/ReportService.cs`, `Services/ProfitabilityReportService.cs`, `Services/SalesTraceabilityService.cs` | Saved gross margins, estimated source results, stage-aware prices and current inventory. TASK-045 deducts classified period costs once and gates recorded-cost operating results on unresolved/overhead/cancelled-direct evidence; finalized net profit and historical closing are not claimed. |
| `Tests/Integration/FactoryFlowTests.cs`, `Tests/Finance`, `scripts/test.ps1` | SQL integration fixtures for mixed sources, partial consumption, allocation history, reversals and replay. Extend the existing runner; `dotnet test` alone is not proof these tests ran. |

## Unresolved accounting decisions — no defaults selected

The existing waste and attribution algorithms describe current behavior only. Prior wording that called them settled business decisions does **not** approve them for this roadmap. Do not change existing behavior during planning, or silently adopt it as the future accounting policy.

| Decision | Explicit questions requiring owner/accountant agreement | Blocks |
| --- | --- | --- |
| D1 — General overhead allocation policy | TASK-045 explicitly classifies direct/shared/period costs, with documentary direct evidence already included in saved operation cost. Shared overhead remains unallocated. No driver, capacity/idle-time treatment, capitalization of newly incurred costs, unpaid-expense/payroll linkage or late-cost policy is selected. | Additional/late direct-cost capitalization, TASK-046 overhead allocation, full factory profit and related TASK-049 expectations. Classification itself is implemented without inventing allocation policy. |
| D2 — Sellable waste valuation | Should waste receive joint cost by weight, a separately assessed recoverable value, another approved basis, or reduce the cost of good output? How are valuation changes, unsold waste, waste revenue and COGS handled? Existing equal-per-kg allocation is not approval. | Replacement TASK-046 joint-output valuation and corresponding waste COGS, TASK-048 margins, related TASK-049 expectations. TASK-047 consumes saved carried cost without a valuation change. |
| D3 — Mixed-batch output attribution | TASK-046 retains proportional input-KG ancestry as an estimate. TASK-048 requests proportional source reporting explicitly identified as an accounting estimate: saved origin weights distribute sold revenue/COGS and current remaining stock with deterministic residuals. Physical/measured output attribution is still undecided; reported source cost is estimated descendant carried cost, not measured source-specific material cost. | New measured attribution methods and their TASK-049 expectations. Existing estimated ancestry and the TASK-048 source-report contract are implemented without changing posted lineage or costing. |
| D4 — Cutover and corrections | TASK-044's approved entry contract records the user's effective date and known batch total, with unused-stock reversal and replacement. Global cutover reconciliation, bulk imports, treatment of existing posted history, closed periods, effective dates of reversals and late costs after partial sales still need agreement. Choose prospective adjustments versus historical restatement explicitly. | Broader cutover work; changes to TASK-046/047 historical costs, historical closing/correction periods and TASK-048 period reports. Saved COGS and present-status sale reporting are implemented. |
| D5 — Profit and comparison definitions | TASK-048 uses the immediately previous calendar month for price changes, weighted averages within the same item ID/stage, and explicit current-status document reporting. The user chose unclassified expense disclosure with unavailable operating result and approved the raw/WIP/finished/waste presentation grouping. Revenue-based gross margin is undefined at zero revenue. Full accrued expense scope and effective-dated historical closing/correction rules remain undecided. | Deferred operating profit/closing portions and related TASK-049 assertions. No raw/finished cross-stage price spread is presented as actual profit. |

Record approved choices, examples, effective dates and approving owner/accountant before dependent implementation. These are business decision gates, separate from the user's future authorization to implement.

## Revised task order and dependencies

| Order | Task | Dependencies and current gate |
| --- | --- | --- |
| 1a | TASK-044 — Opening inventory with historical cost | Implemented: manual dated entry, historical cost, opening provenance, guarded reversal, MVC workflow and regression coverage. Global cutover reconciliation remains an operational prerequisite to entering real balances. |
| 1b | TASK-045 — Expense classification | Implemented: explicit treatments, valid direct links to existing costs, cost identity/capacity, unallocated overhead, period costs, audited legacy review and controlled financial reversal. Additional capitalization/overhead and historical cost corrections remain gated on D1/D4. |
| 2 | TASK-046 — Production cost allocation | Authorized core implemented using existing batch costs, manual new direct-cost fields and estimated ancestry. TASK-045/D1 gate expense-record capitalization/overhead; D2 gates waste valuation changes; D4 gates late-cost adjustments and exceptional-loss/period handling. |
| 3 | TASK-047 — Cost of goods sold | Implemented using TASK-044/046 carried costs and existing posting/cancellation rules. New valuation policies and historical period corrections remain gated on D1/D2/D4; current reports explicitly exclude cancelled documents by present status. |
| 4 | TASK-048 — Profitability and price variance reporting | Implemented; TASK-045 now supplies classified period deductions and recorded-cost operating results with visible review/overhead/completeness gates. Final net-profit/overhead treatment and historical closing remain gated on D1/D4. |
| 5 (release gate) | TASK-049 — Cross-month and mixed-batch regression tests | Final suite requires TASK-044–048 and approved decisions; scenario design starts now and each implementation task must add its own tests, not defer them to the end. |

TASK-044/045, TASK-046's authorized core, TASK-047 and TASK-048's clarified reports are implemented. TASK-049 now verifies their authorized cross-month integration; sellable-waste policy expectations remain blocked. New cost capitalization, overhead allocation, final net profit and historical closing remain blocked. Existing audit findings I11/I20/I25 and tests T03/T07/T10/T15 inform future gates. Current expense classification, quantity/cost conservation and reporting have fresh evidence; overhead allocation does not.

## TASK-044 — Opening inventory with historical cost

**Status:** Implemented under the user's TASK-044 instruction. [Implementation, files, verification and manual steps](docs/TASK-044.md).

**Reuse:** `InventoryService.Receive`, batch quantity/cost balances, movement records, posting transaction/replay infrastructure, item stages and source origins. `OpeningInventoryService` reuses these without purchase debt/payment side effects.

**Missing:** No remaining functionality within the authorized manual opening-entry scope. The workflow now supports each catalog stage, supplied historical cost, self-root opening provenance, entry audit and controlled unused-stock reversal. Bulk schedule import, formal period closing and consumed-stock cost adjustments are future scope, not implemented here.

**Unresolved:** Factory-wide cutover reconciliation and historical cost composition remain operational decisions under D4; the workflow accepts the known supplied total without reconstructing earlier overhead or supplier history. Any future revaluation of supplied waste cost requires D2 agreement. Item stage is validated rather than changed; a different stage uses a separate catalog item, which may share the material's name.

**Acceptance criteria:**
- Opening KG and total historical cost agree exactly with approved opening schedules by item/stage/batch and in total, including unsold prior-period production.
- Opening entries create stock/movements and traceable opening provenance without inventing current purchases, supplier debt, payments, revenue or profit.
- Partial processing/sales consume historical cost and retain the remainder; final consumption clears the rounding residual.
- Duplicate submission cannot add stock twice. Real opening balances must be checked against existing stock before entry; corrections preserve evidence and respect downstream use. Bulk import is outside this implementation.

**Required automated tests:** Opening each stage; differing historical and current prices; mixed opening/purchased input; partial and final consumption; malformed/negative/precision-invalid data; zero-cost handling per approved cutover contract; sequential/concurrent retries, changed payload, rollback, duplicate cutover and reversal dependency guards. Compare opening totals to resulting movement/batch totals and assert no party-ledger side effects.

**Dependencies and migration risks:** Existing posting/inventory/cancellation services, Finance policy and approved TASK-044 entry contract. `OpeningBalance` is appended as enum value 4 without renumbering existing values. No schema migration is needed; EF reports no pending model changes. Opening links and source displays handle the new kind, and purchase/price reports continue to exclude it. Never seed openings over existing stock or infer missing historical cost as zero; an explicitly supplied known zero cost is allowed. Reconcile real balances before entry; reversal keeps original identifiers, dates, costs and movements and blocks any downstream movement history.

## TASK-045 — Expense classification

**Status:** Implemented under the user's confirmed documentary direct-cost contract. [Files, migration, tests and manual steps](docs/TASK-045.md). Stop after TASK-045.

**Reuse:** Expense/category services and UI contracts, optional `DocumentId`, financial request replay, `FinancialCorrection` and dated expense reversal reporting.

**Implemented:** Required direct/shared/period treatment separate from category; finalized production/sorting scope; optional related input/output batch; unique direct receipt identity and active amount cap against saved DirectCost; shared overhead explicitly unallocated; no stock changes; audited one-time legacy review preserving originals; dated full financial reversal and classification-aware reporting. New unknown treatment is rejected. Existing null treatment stays visibly pending until reviewed.

**Missing/stopped:** Capitalization of costs absent from posted operations, policy-based overhead distribution/multitarget splits, incurred/unpaid expense recognition, payroll/direct-cost identity integration and historical cost adjustments. Classification does not authorize these flows.

**Unresolved:** D1/D4 for those stopped flows. Admin/Owner review classification explicitly; approved legacy review is append-only, while posted corrections use reversal/replacement. No automatic inference from category/document or silent revaluation occurs.

**Acceptance criteria:**
- Every new expense explicitly records treatment, amount, date, description/category and audit evidence. Direct entries require eligible operation and optional related batch; policy-dependent multi-operation splits remain stopped.
- Each amount is traceable to inventory capitalization, period recognition or an explicitly unresolved reconciliation item; no amount is both capitalized and deducted again as a period expense.
- Existing production direct-cost inputs and expense payments reconcile without automatically assuming that they represent separate costs or the same cost.
- Legacy unclassified entries remain visibly unresolved until reviewed; correction/reclassification cannot silently rewrite consumed cost or prior profit.

**Required automated tests:** Executed direct/shared/period classification, input/output and invalid operation/batch scope, zero stock/debt effects, known direct receipt versus period double-deduction prevention, duplicate/replay/concurrent capacity checks, unknown historical readability, original audit immutability, review/reversal guards, actual COGS unchanged after financial reversal, period deduction once, cross-month unresolved signed movements, migration upgrade/old replay/downgrade protection and Finance authorization. Allocation/capitalization scenarios without policy remain blocked, not passing guessed tests.

**Dependencies and migration risks:** Existing Expense/Posting/FinancialCorrection services and saved operation DirectCost. `20261008143052_ExpenseClassification` adds nullable legacy fields, audited review/cost-link tables, restricted FKs, unique cost identity and status constraints without rewriting originals. Upgrade/unused downgrade and post-review downgrade refusal are tested. No application database was migrated. Financial expense reversal does not alter inventory; underlying cost correction still needs its approved workflow.

## TASK-046 — Production cost allocation

**Status:** Authorized core implemented and database-verified. See [docs/TASK-046.md](docs/TASK-046.md) for exact scope, residual fix, tests, files and remaining blockers. No historic posting or stock/waste valuation was rewritten.

**Reuse:** Multi-input transformations, measured input KG, persisted consumed cost, direct-cost fields, `Rules.Allocate`, `TransformationInput`, `BatchLineage`, `BatchOrigin` and atomic posting. Keep the existing single-project service organization.

**Missing / stopped portions:** TASK-045 now documents direct paid costs already included in operation DirectCost with identity/capacity safeguards. Automatic capitalization of additional expenses was expressly not approved. General overhead, replacement waste valuation, exceptional/full loss and late-cost adjustments still need policies. Existing origins carry quantity, not a complete measured source-cost ledger. The manual new-direct-cost flow and exact inventory conservation remain verified.

**Unresolved:** D1/D2/D4 and expense-link identity/eligibility. D3's existing proportional fallback is explicitly retained as an estimate by the TASK-046 instruction. Six-decimal stock allocation, final-consumption residual and final-submitted-output cent residual are verified. No overhead driver, new waste value, exceptional-loss account or late-cost adjustment method is selected.

**Acceptance criteria:**
- A production run reconciles measured inputs to outputs plus discarded loss; consumes each input's carried cost rather than current-month purchase prices.
- Consumed input cost plus eligible incremental costs equals output inventory cost plus any separately recognized loss/expense required by the approved policy. No cost is added twice across stages or expense links.
- Partial input consumption preserves unconsumed KG/cost; multistage and mixed outputs retain immutable allocation evidence and reconcilable residuals. Persisted policy versioning for a future valuation-policy change remains dependent scope; no policy change occurred in TASK-046.
- Attribution is labelled according to D3 (including whether estimated); source weight and source cost are not assumed interchangeable. Late costs and reversals follow D4 with explicit effects on unsold inventory and sold quantities.

**Required automated tests:** Unequal-cost/unequal-weight mixed sources from different months; opening WIP; multiple good outputs and sellable/discarded waste; partial inputs and multistage processing; fractional/residual conservation; zero-production overhead and full-loss behavior under approved rules; duplicate costs, late expenses, reversals, concurrent consumption and rollback. Expected numbers must be derived independently from approved policy examples.

**Dependencies and migration risks:** Verified core reuses TASK-044, existing purchases and posting/inventory/transformation/cancellation services. Automatic expense-record integration depends on TASK-045/D1; future valuation/adjustment changes depend on D2/D4. No migration is required; EF reports no pending model changes. New postings reconcile cent display totals separately from authoritative six-decimal stock costs; old cent mismatches remain visible and unchanged. Any future policy versioning/backfill must preserve old `OriginalCost`, origins, movements and sale costs and use an explicitly approved effective-date/correction plan.

## TASK-047 — Cost of goods sold

**Status:** Implemented and database-verified under the user's TASK-047 instruction. See [docs/TASK-047.md](docs/TASK-047.md) for changed files, migration, exact tests and manual steps. Scope stops after TASK-047.

**Reuse:** `SalesService` FIFO/manual allocations, `SalesBatchAllocation.Cost`, inventory consumption residual logic and cancellation quantity/cost reversals. Basic cost capture already exists; do not create a second independent consumption engine.

**Implemented:** Every allocation now saves a six-decimal unit-cost snapshot alongside its existing batch, quantity and historical cost. Finance-authorized sale details and sale reports show revenue, saved COGS, gross profit and revenue-based margin; zero revenue gives an undefined margin (dash). Reports aggregate matching lines across all pages. Opening and production costs flow through existing stock consumption. FIFO date/ID ordering, manual selection, idempotency, concurrency lock and exact cancellation reversals are preserved. The entry screen is unchanged.

**Missing beyond this task:** Historical sale/reversal dating, closed-period valuation and late-cost adjustments remain future scope. Factory net profit and price variance belong to TASK-048. No independent adjustment or return workflow was introduced.

**Unresolved:** D1/D2 govern future upstream valuation changes; D4 governs backdating, reversal periods and closed periods. Saved waste COGS is consumed as carried today; no waste revaluation was approved. Current-status cancelled exclusion is retained and explicitly labelled, so these date-filtered sales reports do not claim historical month-close reconstruction. Returns require a future explicit contract.

**Acceptance criteria:**
- Each sale's COGS reconciles to its saved allocations and explicit approved adjustments. Later purchases, remaining stock changes or price changes do not recompute historical sale cost.
- Selling a portion recognizes only its carried cost; unsold stock retains the balance into later months. A month with purchases and no sales has no sale COGS merely because purchases occurred.
- Partial sales over months plus closing inventory reconcile to available carried cost, accounting separately for approved transfers, losses and corrections.
- Sale cancellation reverses the exact original quantity/cost once under existing dependency rules, retaining the original allocation evidence. Settlement/cheque timing does not change COGS. Effective-dated historical cancellation reporting remains gated on D4.

**Required automated tests:** Partial sales in at least three months, stable FIFO/manual selection, multiple allocation batches and repeated item lines, opening finished goods, no-sale month, later purchase price changes, final-sale residual, carried production/waste costs, reversal and dependency guards, concurrent sale posting/replay, rollback after saved stock/finance changes, full filtered totals across pages, and financial authorization. Existing factory tests cover waste sales and competing consumption; new TASK-047 tests cover saved unit costs and migration upgrade/downgrade/rejection. Late costs and historical reversal-period expectations remain blocked on D4 rather than encoded as guessed defaults.

**Dependencies and migration risks:** Existing TASK-044/046 costs and posting/cancellation services. `20261008133911_SaleAllocationUnitCost` adds decimal(21,6) UnitCost and backfills exclusively from saved Cost/Quantity, including cancelled sales. It rejects nonpositive allocation quantities, negative costs and line/allocation quantity mismatches. Review ambiguous source evidence; never infer historical costs from today's balances/prices. Existing IDs/costs/quantities/audit fields remain unchanged; the SQL backfill advances allocation rowversions. Downgrade removes only UnitCost. Rehearsed on a disposable database migrated to the actual preceding migration and on a fresh database. The application database was not migrated. D4 still gates historical period reconstruction.

## TASK-048 — Profitability and price variance reporting

**Status:** Implemented within the user's clarified scope: disclose unclassified expenses, defer operating result, and use the confirmed inventory stage grouping. [Implementation, filter/date rules, files and manual steps](docs/TASK-048.md). No net-profit or historical-close completion is claimed. Stop after TASK-048.

**Subsequent TASK-045 integration:** Classified period movements are deducted once for whole-factory recorded-cost results. Active unknown/shared/cancelled-direct evidence and unresolved signed movements within each month keep approved results unavailable. Legacy review is explicit and audited. Known period totals remain visible separately; no general expenses are assigned to slices or invented to complete net profit. See [docs/TASK-045.md](docs/TASK-045.md) for the current completeness contract; the TASK-048 document records its earlier implementation boundary.

**Reuse:** Report controller/service/filter contracts, sales revenue lines, saved allocation costs, expense/reversal dates, inventory cost balances, source traceability and weighted monthly price calculations.

**Implemented:** Six real RTL report sections under Reports: material gross profitability, estimated source profitability with partial realization/remaining stock, monthly gross profitability with unclassified expense disclosure and distinct debt/collections, weighted same-stage price comparison, current inventory groups and signed expense movements. Full-result totals share the row filters and survive pagination. Source contributions reconcile exactly to actual sales. Missing attribution evidence blocks dependent reporting visibly; independent actual material COGS remains available. Reports are read-only and Finance-authorized.

**Missing/deferred:** Approved period-expense classification/deduplication, final operating result, complete incurred expenses, historical month-close inventory and late-cost adjustments. Current inventory dates select receipt cohorts, not historical closing balances; cancelled documents follow the existing current-status rule. General expenses remain separately labelled all-factory context under material/source slices because no allocation is approved. Unsupported inventory/customer or expense/material filters are rejected; unsupported settlement allocation totals are unavailable rather than fabricated.

**Unresolved:** D1/D2/D4 and incurred-expense completeness. TASK-048's source proportional estimate, previous-calendar-month price comparator and stage grouping are documented; they do not approve new overhead/waste valuation or physical attribution. Do not call incomplete-cost gross profit actual factory net profit.

**Acceptance criteria:**
- Show revenue, saved COGS and gross profit (`revenue - COGS`); unclassified expenses/overhead are separate and operating result unavailable under the user's clarification. Approved period deductions require TASK-045, identity/deduplication rules and future tests; capitalized expenses must not be deducted again.
- Reconcile actual carried cost to current raw/WIP/finished/waste value with no double-counted consumed intermediates. Historical closing bridges remain dependent on D4 and effective-dated correction evidence.
- Period profitability follows sold quantities across months; unsold output is inventory, not realized profit. Batch views distinguish realized results from remaining value and apply only approved D3 attribution.
- Price variance remains a separately labelled trend with explicit comparator, quantity weighting, units and missing-baseline handling. Same-month purchase/sale spread is never labelled actual profit.
- Approved period/item/batch filters and totals reconcile across pages and drill down to source transactions; incomplete cost evidence is visible. Finance access controls continue to protect costs and profit.

**Required automated tests:** Executed: prior-month cost in later sales, unsold purchase cost, partial mixed-batch realization/remaining value, no automatic subtraction of unclassified linked expenses, gross-profit reconciliation, debt/collection separation, dated expense reversals, source/full-sales reconciliation, weighted prices and previous-month/empty/partial-month cases, consistent material/stage/supplier/customer/source filters, current receipt-cohort inventory, paging/same-name IDs, read-only invariance, missing ancestry and financial authorization. Policy-dependent finalized expense deductions and historical closing expectations remain deferred; no passing test claims those outcomes.

**Dependencies and migration risks:** Saved TASK-044/046/047 costs, persisted origin weights, dated finance ledger and expense corrections. Final operating result depends on TASK-045/D1; historical closing on D4. No entity/schema/posting changes or migration are needed; EF reports no pending model changes. Tests use isolated disposable databases. No application database was modified, no historical value rewritten and no period snapshot fabricated.

## TASK-049 — Cross-month and mixed-batch regression tests

**Current status (subsequent implementation instruction):** The exact September opening / October purchases / November production and sale / December sale scenario passes, with **96 new checks and 1,111 full-run database checks** through `scripts/test.ps1`. Reconciliation is 23,000 material + 3,000 direct = 26,000 manufactured = 20,000 COGS + 6,000 remaining value; 27,000 revenue − 20,000 COGS = 7,000 gross profit. Supplemental fixtures cover partial processing, stages, lineage estimates, cost immutability, direct/period/shared treatments, replay, SQL rollback, concurrent sale/production and rounding. Build has zero warnings/errors; no pending model changes. No production defects surfaced, no runtime code/schema changes or migration were required, and all postings used disposable SQL databases. Sellable-waste valuation, overhead allocation and historical closing remain blocked; they are not counted as passing scenarios. See [docs/TASK-049.md](docs/TASK-049.md) for exact coverage, results, changed files and risks. Stop after TASK-049.

The following original planning contract is retained as historical scope; its wider policy-dependent release requirements are not all implemented. The current status above supersedes its statement that no tests were authorized or run.

**Reuse:** In-project SQL integration runner, factory flow fixtures, finance replay/correction tests, existing conservation checks and `scripts/test.ps1`. Keep automated coverage within the single MVC project rather than adding an architectural layer.

**Missing:** Deterministic cross-month accounting fixtures, cost conservation after every stage, policy-specific expected results, report-to-ledger reconciliation, migration rehearsal and a real executed-test result gate. Existing stock-quantity checks and isolated allocation assertions do not establish full profit correctness.

**Unresolved:** D1–D5 expected results, precision/tolerances, supported migration baselines and period-close behavior. A blocked policy scenario is not a passing test and must not encode the current algorithm as an unapproved default.

**Acceptance criteria:**
- Build a fixture with known opening raw/WIP/finished KG and historical cost, two differently priced purchase batches in different months, measured unequal inputs mixed in a later run, partial input use, multiple outputs including waste, direct/general expenses, and partial finished sales in at least three months. Include a month with stock purchases but no sales and a sale month without purchases.
- At each event and month end independently reconcile KG, carried cost, origin/lineage quantities, allocations, COGS, remaining value, expense treatment and profit. Include separate signed expectations for approved D1/D2/D3 policies; no guessed numbers.
- Add later-period cancellation, late expense, replay/concurrency, final residual and opening cutover/duplicate cases; compare aggregate profit across months with the full-period result and explain approved adjustments.
- Rehearse upgrades on copies of supported existing databases, preserving existing costs/identifiers and verifying reconciliation/rollback. Actual migration lineage must be inspected, not inferred from filenames.
- The documented runner must execute the added checks, fail on an incorrect expected total and report executed check counts. Use controlled business dates for time-sensitive scenarios and isolated disposable databases only when implementation/testing is authorized.

**Required automated tests:** The composite fixture above plus all focused tests in TASK-044–048; service-level invariants, report integration/filter tests, finance authorization tests and upgrade/rollback tests. Numeric fixture values and policy-dependent expected costs must be reviewed before implementation. No tests are implemented or run in this documentation task.

**Dependencies and migration risks:** Design scenarios alongside TASK-044/045; add tests with each task; final release gate depends on TASK-044–048 and D1–D5. Current migration sources contain multiple initial-looking entries: establish actual applied history before any future upgrade rehearsal. Never point destructive self-test cleanup at the application database or treat `dotnet test` success without executed cases as verification.
