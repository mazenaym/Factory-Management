# TASK-045 — Factory expense classification

Implemented and verified **8 October 2026, Africa/Cairo** in the existing single ASP.NET Core MVC project. Work stops after TASK-045.

## Approved direct-cost contract

The user explicitly selected: **document costs already included; block additional capitalization**.

Direct expense entries are evidence of paid costs already included in a posted sorting/production operation's saved DirectCost. They do not add inventory value, change posted operation costs, rewrite COGS or create another capitalization. A newly incurred cost absent from the operation requires a separately approved cost-adjustment workflow, which is not implemented here. There is no overhead allocation policy or replacement waste valuation in this task.

## Complete workflow

The existing expense entry screen now requires category, amount, date, description and a separate accounting treatment. Category does not determine treatment: the same electricity category can have different treatments. Existing payment method, reference and notes are retained.

| Treatment | Arabic label | Posting behavior |
| --- | --- | --- |
| DirectProduction | مصروف تشغيل مباشر | Requires finalized sorting/production operation, a stable unique cost reference and explicit confirmation that the amount is already included. Optional batch must be an actual input/output of that operation. Saved status: IncludedInOperationCost. |
| SharedProductionOverhead | مصروف تصنيع عام | Remains Unallocated. No operation/batch assignment or capitalization without policy; reports disclose it and withhold approved operating results. |
| PeriodOperating | مصروف عام على المصنع | NotApplicable allocation status. Does not modify inventory; classified signed expense movements are deducted once from factory operating results where reporting completeness/scope permits. |

Operation/batch controls and the confirmation appear only for direct treatment; batch options follow the selected operation. Server validation independently rejects unrelated batches, missing/cancelled/non-production operations, invalid treatments, unsupported links and unconfirmed additional cost. All eligible operations are selectable, rather than restricting the workflow to the newest 100 documents.

New expense details show original fields, treatment, allocation status, operation/batch links, normalized direct-cost reference, creation audit, review history and any financial reversal. The expense list and report show treatment/status and link to details, review and reversal. Finance authorization remains Admin/Owner. Arabic RTL and existing top-level navigation are preserved.

## Duplicate prevention and atomicity

Posting/review reuse PostingService.Idempotent, durable request fingerprints, the serializable SQL transaction and shared FactoryPosting application lock. Classification, operation/batch, reference and confirmation participate in new fingerprints. Failed requests roll back and do not consume their keys. Concurrent same-key requests create one expense; competing different expenses cannot exceed direct-cost evidence capacity.

For direct evidence:

```text
sum(active direct expense amounts linked to operation) + proposed amount
    <= operation's existing saved DirectCost
```

Cost references are trimmed and uppercased, at most 100 characters, unique across the factory in ExpenseDirectCostLink. Use the same stable receipt/cost identity for the same expense; include vendor/invoice/line identity when needed. The database unique index protects the registry. References remain reserved after reversal so old evidence cannot be silently reused. Direct entries cannot reuse an existing expense reference, and period/shared entries cannot reuse a known direct-cost reference. Provided references on new period/shared entries also cannot duplicate existing expense references. Without physical source evidence, the system cannot detect two differently labelled references that a user incorrectly declares to be different expenses; the form explicitly prohibits this and requires direct-cost confirmation.

Direct-cost evidence is not a new supplier invoice, payable, payment or inventory movement. No stock/cost amount is written by expense posting or classification review.

Pre-classification successful request fingerprints/results remain valid for exact **service-level** replay, including the old result 0. Unknown treatment on a new request is rejected. The new MVC form requires explicit treatment/description; it does not infer one for an old form.

## Historical records and correction

The migration leaves existing AccountingTreatment, AllocationStatus and InventoryBatchId null. Null means **unknown — needs review**, never a period-expense default inferred from category or DocumentId. Existing amounts, dates, descriptions, references, document links, audit fields and rowversions remain intact.

Admin/Owner can explicitly review an active historical unknown expense from its details screen. The review requires the original rowversion and a reason. ExpenseClassificationReview is a separate audited, one-per-expense decision; its operation/batch and treatment are validated with the same rules. Direct reviews reserve cost identity/capacity across both new expenses and historical reviews. The original Expense remains unchanged, including timestamps and version. Repeated requests replay one review; new attempts to alter a reviewed classification or review a reversed expense are rejected.

Amounts/classifications already posted are corrected through the existing full financial reversal plus a documented replacement with a clear correction reference/notes. There is no silent edit endpoint. The original expense and classification/review remain readable. A direct-cost reference is not automatically freed by reversal; replacements must have a distinct auditable correction identity and pass capacity checks.

FinancialCorrection continues to record a negative amount at its own business date. It is a financial expense-record reversal, **not** an inventory/production/COGS revaluation. If the underlying manufacturing cost itself must change, the approved adjustment policy/workflow is still required. Existing stock and operation cancellation behavior was not changed. Active direct evidence attached to a subsequently cancelled operation blocks an approved operating result pending review.

## Reporting integration

Expense reports use the original treatment or its explicit historical review, without changing original records. Original/reversal movements retain their original/correction dates. Current reviewed classification applies to the dated expense evidence; screens explicitly do not claim a historical closed-period reconstruction.

Factory monthly reports now show known classified period costs separately from unknown expense movements, included direct evidence and unallocated overhead. Only classified period cost enters the subtraction; direct carried costs already reach profit through COGS and are not deducted again. No shared overhead is automatically added to inventory or guessed to be a period expense.

An operating result from the recorded classified ledger is available only for whole-factory scope when there are no active unresolved legacy expenses, unallocated overhead or cancelled-operation direct evidence, and no nonzero unresolved signed expense movements in the selected window. It is labelled a result based on current recorded costs, not proof of complete incurred expenses or finalized accounting net profit. Material/source/customer slices do not receive invented general-expense allocations.

Each monthly row checks its own signed movements. A later reversal does not finalize an earlier month with an unknown/shared original movement; a zero net across a longer interval does not imply every individual month is fully classified. Example: an unknown expense 10 in September reversed −10 in October can net zero across the full interval while each month's operating result remains unavailable. Visible warnings explain both current outstanding reviews and these historical signed-movement limits.

## Database migration impact

Migration: **20261008143052_ExpenseClassification**; generated designer and ApplicationDbContextModelSnapshot are included.

- Add nullable AccountingTreatment, AllocationStatus and InventoryBatchId to Expense, without defaults or updates to old values.
- Add audited ExpenseClassificationReview and ExpenseDirectCostLink tables.
- Add restrictive foreign keys, one-per-expense indexes, the global unique direct CostKey index and treatment/status/reason check constraints.
- Downgrade works before any classifications are recorded. It refuses with SQL error 51045 when treatments, reviews or direct links exist, preventing silent audit loss. A post-use rollback needs backed-up evidence and a reviewed rollback/deployment plan.

The upgrade rehearsal starts from actual prior migration **20261008133911_SaleAllocationUnitCost**, inserts old-schema evidence and an old request fingerprint, then checks unchanged originals/rowversions, null treatments, exact old replay, pre-use downgrade/re-upgrade, explicit review and post-review downgrade refusal. Fresh migration is exercised by all business/HTTP harnesses.

Before deployment: back up the application database, verify applied migration history, rehearse on a copy and apply `dotnet ef database update` during a controlled deployment. Start historical review with the owner/accountant's records. No application database was migrated or modified during this task.

## Executed verification

| Command | Result |
| --- | --- |
| `dotnet build --nologo` | Passed; zero warnings/errors. |
| `./scripts/test.ps1` | Actual in-project business runner: **1,015 SQL-backed checks passed**. |
| `python scripts/verify-expense-classification-http.py` | **38 real MVC/SQL HTTP checks passed**. |
| `python scripts/verify-profitability-http.py` | **52 existing reporting HTTP checks passed** with classification-aware warnings/validation. |
| `dotnet ef migrations has-pending-model-changes --no-build` | No pending model changes. |

GUID-named disposable databases only; expense-classification fixtures, migration rehearsal and HTTP databases are removed after execution. Existing posting, production, COGS, payroll and finance regressions remain in the actual runner. Mandatory classification fixtures now specify treatment explicitly; TASK-048's legacy-unknown fixtures remain deliberately unknown historical records.

Focused numeric expectations: an operation consuming 100 KG / 1,000 EGP plus 300 direct cost carries 1,300 into 100 finished KG. Documenting a 100 EGP direct expense does not change 1,300. Selling 50 KG at 20 produces revenue 1,000, COGS 650 and gross profit 350. A classified period expense 50 gives recorded operating result 300 when no unresolved overhead/reviews remain; reversing it returns 350. A shared expense 80 stays unallocated and blocks that result until resolved/reversed. A historical expense 20 explicitly reviewed as period cost participates once, yielding 330, while its original record remains byte-for-byte equivalent in tested fields.

Tests cover both batch inputs/outputs, invalid scope/treatment, unknown new postings, reference duplication across direct/period treatment, capacity and concurrent races, same-key replay, rollback/no request reservation on failure, historical original/audit immutability, one-time/stale/reversed review guards, exact financial reversals without COGS changes, cross-month completeness, migration upgrade/downgrade guards and inventory-ledger cost conservation.

The HTTP harness checks CSRF-backed classified posting, Arabic labels/RTL, conditional controls, direct evidence and duplicate errors, period/shared details, legacy review/audit preservation, warnings, reversal, role authorization and unchanged stock. It verifies server-rendered controls/validation; the JavaScript option filtering is also listed in manual verification.

## Changed files

| Area | Files |
| --- | --- |
| Classification data | `Models/Common/Enums/ExpenseAccountingTreatment.cs`; `Models/Finance/Expense.cs`, `ExpenseClassificationReview.cs`, `ExpenseDirectCostLink.cs`; `Data/Configurations/ExpenseClassificationConfiguration.cs` |
| Migration | `Data/Migrations/20261008143052_ExpenseClassification.cs`, its designer, `ApplicationDbContextModelSnapshot.cs` |
| Services/controller | `Services/ExpenseService.cs`, `ExpenseClassificationService.cs`, `ReportService.cs`, `ProfitabilityReportService.cs`; `Controllers/ExpensesController.cs`; `Program.cs` |
| View models | `ViewModels/Finance/CreateExpenseViewModel.cs`, `ReviewExpenseViewModel.cs`; `ViewModels/Reports/ReportPageViewModel.cs` |
| RTL UI | `Views/Expenses/Create.cshtml`, `_TreatmentFields.cshtml`, `Details.cshtml`, `Index.cshtml`, `Review.cshtml`; `Views/FinancialCorrections/Reverse.cshtml`; `Views/Reports/Index.cshtml` |
| Tests/harnesses | `Tests/Finance/ExpenseClassificationTests.cs`, `ExpenseClassificationMigrationTests.cs`, `FinancialCorrectionTests.cs`, `FinancialIdempotencyTests.cs`; `Tests/Integration/FactoryFlowTests.cs`, `ProfitabilityReportTests.cs`; `scripts/verify-expense-classification-http.py`, `verify-profitability-http.py` |
| Documentation | This file, `IMPLEMENTATION.md`, `PROJECT_AUDIT.md`, `README.md` |

## Manual verification

1. On a backed-up test copy, apply the migration and sign in as Admin/Owner. Open Expenses → Create. Select the same electricity category once as a period expense and once as shared overhead; verify the classification is independent of category.
2. Switch among the three treatments in a browser. Confirm operation/batch fields appear only for direct cost. Pick an operation and confirm only its input/output batches remain selectable.
3. Choose a finalized operation with known saved direct cost 300. Record direct cost 100 with a unique invoice/line reference and included-cost confirmation. Verify saved cost remains unchanged, and the same reference/new key or a claim exceeding remaining capacity is refused. Test an unrelated/cancelled operation and unrelated batch.
4. Post period cost 50 and shared overhead 80. Check unchanged stock value, the period/status labels and unallocated overhead warning. Inspect expense/report details and the recorded-cost operating result gates.
5. Find a migrated unknown expense, read its original details and explicitly review treatment with a reason. Verify the original remains unknown/preserved while the separate review and effective treatment appear. A second review must not silently edit it.
6. Reverse a period/shared expense through FinancialCorrections with a date/reason. Confirm the original remains, the dated negative movement nets the appropriate financial total and COGS/stock costs do not change. Test an earlier month separately from the reversal month.
7. Repeat a posted request with the same key. Verify one expense/cost-link/review. Sign in as Employee or anonymously and attempt expense entry/details/review; financial endpoints must deny/challenge access.
8. For a real cost correction not already included in posted production, stop that dependent action and obtain the separate adjustment policy/workflow; do not use this form to increase historical stock costs.

## Remaining dependencies

TASK-045 is implemented under the approved documentary direct-cost contract. Additional/late cost capitalization, overhead drivers/distribution, multibatch overhead allocation, waste revaluation and effective-dated closed-period corrections remain unapproved/unimplemented. TASK-049's comprehensive accounting release gate remains planned. No feature work proceeds beyond TASK-045.
