# TASK-048 — Factory profitability and price variance reporting

Implemented **8 October 2026, Africa/Cairo**, within the existing single-project ASP.NET Core MVC application. Reports use real database records and saved COGS. Work stops after TASK-048; TASK-049 was not implemented.

## Approved scope and remaining block

The user explicitly selected **disclose unclassified expenses and defer the operating result**. No existing expense has an approved inventory/period/duplicate-cost classification, and document linkage or category alone does not establish one. Reports disclose registered expense movements and unallocated overhead separately, leave approved period-expense deductions and the operating result unavailable, and do not claim finalized factory net profit. They never deduct a linked expense a second time simply because production already carries direct costs into COGS.

The user also approved these inventory presentation groups:

| Processing stage | Inventory group |
| --- | --- |
| Mixed, SortedRaw | Raw materials — خامات |
| Crushed | Work in progress — تحت التشغيل |
| Granulated | Finished goods — منتج تام |
| SellableWaste | Sellable waste — هالك قابل للبيع |
| Other | Separate unclassified group — أخرى |

General overhead allocation, a replacement waste valuation, late-cost/closed-period adjustments and complete incurred-expense recognition remain unresolved. No defaults or accounting posting changes were introduced. Once TASK-045 supplies an approved classification/expense identity contract, deduction of eligible period costs exactly once and a finalized operating result can be implemented and tested. That dependent portion is deliberately unavailable today under the user's instruction.

## Usable reports

Open **Reports → ربحية الشغل والأصناف والدفعات**. All six sections remain under Reports, with existing Finance authorization (Admin/Owner). No new top-level navigation item was added.

| Section | Behavior |
| --- | --- |
| ربحية الأصناف | Sold KG, saved revenue, weighted average sale price, historical COGS, average COGS/KG, gross profit and revenue-based margin. Separate item IDs and stages prevent merging identically named raw/finished items. |
| ربحية الدفعات | Purchase/opening source quantity and historical original cost, net source consumption, attributable current remaining KG/value including downstream outputs, period descendant sales KG/revenue/COGS and realized gross profit. Opening sources have no invented supplier. Partial stock is labelled a partial result; zero remaining stock is not called a finalized accounting close. Source links open batch details. |
| ربحية الشغل | Monthly revenue, historical COGS and gross profit; separate unclassified registered expense movements; unavailable approved deductions/operating result; dated receivables, payables and net collections where their scope can be determined. Current inventory value is a separate metric and never labelled historical month-end inventory. |
| فرق الأسعار | Weighted purchase/sale averages for the same item ID/stage, historical sold COGS/KG and gross profit/KG. Percentage changes compare the immediately preceding calendar month. Missing or zero baseline gives a dash. Opening inventory is excluded from purchase prices. |
| قيمة المخزون | Current raw/WIP/finished/waste quantity and historical remaining value, item/stage rows, category totals and complete-result totals. No market revaluation. |
| مصاريف المصنع | Original positive expense and dated negative correction movements, category/reference document, signed amount and explicit unclassified status. Original records are not removed from their original period. |

COGS always comes from saved sale allocations; revenue from posted sale-line totals. Gross profit equals revenue minus COGS. Average prices/costs divide aggregate amounts by aggregate KG; margin divides aggregate gross profit by aggregate revenue, never averages individual percentages. Zero KG/revenue gives an undefined rate or margin rather than division errors. Six-decimal amount displays preserve exact cost and attribution reconciliation.

## Source attribution contract

TASK-048 requests proportional mixed-source attribution labelled as an accounting estimate. Reports reuse persisted BatchOrigin quantities from the existing proportional ancestry engine. They do not infer physically verified source identity or change batch lineage or costing.

For each saved sale line, distribute its saved revenue across its allocation quantities in allocation-ID order. For each allocation, distribute its saved quantity, revenue contribution and historical Cost across saved origin weights in source-ID order. Six-decimal truncation assigns the deterministic residual to the final allocation/source. Revenue, COGS and KG therefore reconcile exactly across all sources. Selected supplier/source filters retain only those contributions; attribution happens before filtering so shares are never renormalized to the selected source.

Current stock KG and RemainingCost are similarly attributed across saved origins. Root stock and downstream output stock are counted once each at their current availability; already consumed intermediate stock is not added again. Direct production cost stays in downstream cost; it is not subtracted again from source profit. Original source cost remains separate from the estimated descendant COGS, which can include processing costs.

Net source consumption uses actual negative non-reversal movements minus positive consumption reversals. A negative receipt reversal is not called consumption. Cancelled purchase/opening roots are excluded by current status. Downstream KG need not equal original consumed KG because processing can discard waste or split outputs. The report displays original source metrics for the full source lifetime and selected descendant metrics separately.

Missing/invalid ancestry blocks only reports requiring source attribution, with a visible validation explanation; no fabricated source shares are produced. Material COGS without a supplier/source filter remains available from actual saved allocations independently of ancestry. Zero-weight persisted origins caused by existing rounding are permitted when the complete origin weights reconcile to positive original KG.

## Date and filter rules

These are labelled on the screens:

- **Sales/prices:** Inclusive posted document dates; only currently finalized sales/purchases. A sale cancelled later is excluded even when viewing its earlier month. This preserves TASK-047's current-status contract and is not an effective-dated historical closing report.
- **Expense movements:** Original Date for the expense, FinancialCorrection.Date for the signed reversal. This follows the existing dated correction records.
- **Collections:** Net customer settlement ledger movements in the selected interval, including dated payment reversals. Cash/bank/cleared-cheque settlements are included; pending cheques are not collections. Collection is separate from revenue and does not establish a factory cash-book balance.
- **Receivables/payables:** Positive net balance per party from dated ledger entries through the selected month-end or partial range-end. Party credits are not added to receivable/payable totals. Final summary is the final-date balance, not a sum of monthly balances.
- **Inventory valuation:** A current balance, with dates selecting batch receipt cohorts. Default dates span all receipts. A narrowed date range shows today's remaining inventory of batches received in that range, explicitly **not** stock as it stood at the historical end date. The existing movement model lacks independent business-effective reversal dates required for historical inventory closing.
- **Source report:** Dates and customer filter realized sales; original/consumed source metrics cover its lifetime and remaining inventory is current. Item/stage selects sold and remaining descendant materials, while original root quantity/cost remains the full source's historical evidence. Stock is not assigned to a future customer.

Item and processing-stage filters use item identity/stage. Supplier filters select purchase roots and their estimated sale/stock shares; unknown-supplier opening roots are excluded when selecting a supplier. Batch filters require a purchase/opening root. Customer filters select actual sales. Purchase prices have no customer relationship, so customer filters affect only the selling side; the screen explains this explicitly.

Inventory rejects customer filtering rather than silently assigning unsold stock to a customer. The unclassified expense report supports dates only and rejects material/stage/supplier/customer/source filters because there is no approved expense allocation. Monthly sales can be sliced, but accompanying unclassified factory expenses remain explicitly labelled **all factory**, without being deducted or assigned to the slice. Receivables/collections are unavailable under material/stage/supplier/source slices because no approved settlement allocation exists; supplier payables are also unavailable for customer-only reports. Customer reports omit inventory value. These unavailable amounts are never replaced with zero or falsely filtered global totals.

Detail rows and their matching summary metrics derive from the same filtered contributions. Summaries cover all results, not just the 50-row page. Pagination preserves every active filter. Reports read within a serializable database transaction for consistent totals across queries and make no writes. Reads can briefly block postings; the straightforward in-process aggregation suits the current small-factory application. Larger-scale query optimization is future work, not an architectural refactor.

## Independent database expectations

| Fixture | Verified result |
| --- | --- |
| October source A purchase 100 KG / 1,000 EGP; B opening 100 KG / 2,000 EGP; process 40 KG of each plus 300 direct cost into 70 KG finished + 10 KG waste | Material cost 1,200 + 300 = 1,500; finished cost 1,312.50 and waste cost 187.50 under unchanged existing valuation. |
| November sell 35 finished KG at 50 | Revenue 1,750, COGS 656.25, gross profit 1,093.75, margin 62.5%, average COGS 18.75/KG. Unsold October purchases are not November expense. |
| A/B estimated realized shares | Each: revenue 875, COGS 328.125, realized gross profit 546.875. Their sum equals actual sales exactly. |
| A/B remaining stock with descendants | Each retains 82.5 attributable KG; value A 1,021.875 and B 1,621.875. Source consumption remains 40 KG each. Results remain partial. |
| Add opening WIP 20 KG / 400 | Current group values: raw 1,800; finished 656.25; waste 187.50; WIP 400. Total 3,043.75. |
| November unclassified overhead 100 plus expense 300 linked to the same production | Registered expense movements disclosed as 400; gross profit remains 1,093.75; approved deduction and operating result unavailable. No duplicate subtraction. |
| Expense 25 in October, correction −25 in November | Original remains in October, reversal in November, full interval net zero for that expense. |
| Collect 200 against the November sale | Revenue remains 1,750; collections 200; customer receivable 1,550; factory supplier payable 1,000. |
| Price item October purchases 100 KG at 10 and 300 KG at 20 | Weighted purchase average 17.5. Selecting October 2 onward retains only 300 KG / 6,000 EGP, average 20. |
| Price item October sale 50 KG at 30; November sales 100 KG at 40 with historical COGS 1,500 | November selling average 40, COGS/KG 15, gross profit/KG 25; selling change 33.333333%, COGS change 50%. No November purchases gives missing purchase average/change. |
| 51 same-name separate material IDs for one customer | 50 rows then 1; both pages show full revenue 255 and COGS 102; summed detail revenue agrees exactly. |

Tests also verify current-status cancellation, source-consumption reversal, existing cancellation dependency guards, cancelled source exclusion, read-only stock/finance invariance, unsupported/invalid filter rejection, and independent availability of actual COGS when ancestry evidence is missing.

## Verification and changed files

| Command | Result |
| --- | --- |
| `./scripts/test.ps1` | Actual in-project SQL runner; **970 checks passed**, including a separate migrated disposable profitability database and stock quantity/cost conservation. Build: zero warnings/errors. |
| `python scripts/verify-profitability-http.py` | **52 real MVC/SQL HTTP checks passed**: all six RTL sections, actual amounts, partial source labels, notices, validation, Reports integration, read-only behavior, cancellation and Admin/Owner versus Employee/anonymous access. |
| `dotnet ef migrations has-pending-model-changes --no-build` | No pending model changes. |

No entity, posting service, valuation behavior, existing posted record or schema changed. No TASK-048 migration is required. Test databases `PlasticFactory_Profitability_Test_<GUID>` and `PlasticFactory_ProfitabilityUi_<GUID>` are created/migrated and removed by their respective harnesses. The application database was not modified.

Changed/new files:

- `Services/ProfitabilityReportService.cs`
- `ViewModels/Reports/ProfitabilityReportViewModel.cs`
- `Controllers/ReportsController.cs`, `Program.cs` (report action/service registration)
- `Views/Reports/Profitability.cshtml`, `Views/Reports/Index.cshtml`
- `Tests/Integration/ProfitabilityReportTests.cs`, `Tests/Integration/FactoryFlowTests.cs`
- `scripts/verify-profitability-http.py`
- This document, `IMPLEMENTATION.md`, `PROJECT_AUDIT.md`, `README.md`

## Manual verification

1. Sign in as Admin/Owner, open Reports and follow the profitability link. Switch among all six sections; verify Arabic RTL, date controls, relevant filters and print support.
2. Create the October purchase/opening/production fixture above on a test copy; sell 35 KG in November. Filter by finished item and November. Verify the material figures, average costs and gross margin.
3. Inspect each source batch. Verify realized shares, remaining inventory values, partial-result labels and the accounting-estimate notice. Select a supplier and confirm only its source shares remain. Open the source batch link to inspect provenance.
4. Open valuation with default dates for all current receipts, then narrow to November to see only November receipt cohorts. Check the explicit current-balance notice and confirmed raw/WIP/finished/waste grouping.
5. Record overhead and a production-linked expense. Verify they appear as unclassified movements without silently reducing gross profit or presenting a finalized operating result. Add a dated expense correction and check each period's signed movement.
6. Record a customer collection. Verify it appears separately from revenue and reduces dated receivables; check payables independently. Select a material/source slice and confirm unsupported settlement totals are unavailable.
7. Check weighted price averages with unequal purchase quantities, same item/stage identity and the immediate previous-month comparator. Test an empty month and a partial-month date range.
8. Cancel an eligible sale, verify its exclusion under the displayed present-status rule, and confirm current restored stock value. Repeat with an existing dependent operation and verify the original cancellation guard remains.
9. Sign in as Employee or browse anonymously; financial report URLs must deny/challenge access. With more than 50 rows, verify page totals remain full-result totals and filters persist.

## Roadmap

TASK-044, TASK-046 core and TASK-047 remain implemented. TASK-048's reports are implemented within the clarified scope above; approved expense deductions, final operating profit and historical inventory closing remain deferred. TASK-045 is the expense-classification dependency, with overhead/late-cost policy gates. TASK-049's comprehensive accounting release gate still depends on those policies and deferred results; these focused reporting tests do not complete it. No work proceeds beyond TASK-048.
