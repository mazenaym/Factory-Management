# Verification — 7 October 2026

## Automated checks

- `dotnet build`: succeeded with 0 warnings and 0 errors.
- `dotnet run --no-build -- --self-test`: **44 checks passed**, using a fresh SQL Server LocalDB database and the actual migrations.
- Coverage includes purchases, mixed-source sorting, crusher/granulator transformations, partial quantities and payments, proportional lineage, waste costing, FIFO/manual allocations, rollback, concurrent consumption, request replay, cancellation, payroll/advances, cheque settlement, associations, weighted prices and stock reconciliation.
- Final regressions verify historical sale source quantities after later consumption and persisted expense notes.
- The temporary test database is removed afterward; the demonstration database remains.

## Browser acceptance checks

The Arabic MVC forms were exercised against the development database:

- Created supplier/customer/item records and purchases of 600 KG at 7 and 400 KG at 8.
- Sorted 200 + 300 KG into 400 KG raw material, 50 KG sellable waste and 50 KG discarded waste. Raw-material origins were 160/240 KG.
- Crushed 300 KG into 270 KG, then granulated 270 KG into 250 KG, with direct costs of 150 and 270 respectively.
- Sold 200 KG granules by manual selection and 20 KG sellable waste by FIFO. Invoice total 2,440; payment 1,000; remaining invoice balance 1,440.
- Confirmed the remaining granule batch was 50 KG, attributed 20/30 KG to its original purchases.
- Recorded attendance, an advance and payroll; confirmed net amounts of 1,950 and 1,450 and completed the separate finalize/paid lifecycle.
- Cashed an incoming cheque and returned an outgoing cheque.
- Created a 20-month association, paid the first 5,000 installment, and confirmed 95,000 remaining and the next due date.
- Recorded expenses in all six seeded categories and loaded all 14 reports.
- Inspected the RTL inventory page at a mobile viewport.

These are executed scenarios, not exhaustive production certification. Demo records remain available for inspection. Operating assumptions and extension boundaries are documented in README.md.


## UI consolidation and associations — 8 October 2026

- Final business regression suite: **60 checks passed**. Added coverage for whole-roster rollback, replay prevention, partial days/overtime, payroll locks, preservation of already-recorded attendance, consolidated balances, and batch workbench origins.
- Association summary tests cover multiple associations, partial/full payments, next due date, payout turn, month-end date clamping, future prepayments and pagination-independent monthly totals.
- No entity/schema changes were made for this UI work.
- Browser scenario: created an inline supplier, purchased 100 KG at 7 with 200 paid; sorted into 90 KG raw, 5 KG sellable waste and 5 KG discarded; crushed 90 into 80 with 45 direct cost; granulated 80 into 75 with 80 direct cost. The selected batch carried across the operating workflow.
- Created an inline customer and sold 30 KG at 12 using default FIFO with 100 collected. Verified total 360 and remaining 260, then recorded an on-account collection of 50 and verified party balance 210.
- Recorded a quick expense of 25 with category and notes; the optional custom description defaulted to the category.
- Saved both workers' 8 October attendance from one roster, preserving absence and 2 overtime hours.
- Created the explicitly named demonstration association `جمعية تجربة سهولة الاستخدام` (100 per month, 3 rounds, payout turn 2). Recorded 40 against the first installment; its card showed partial payment, 60 remaining on that installment and 260 for the association. The monthly summary updated by exactly 40. The browser rejected 61 against the 60 remainder.
- Desktop and 390-pixel phone layouts were inspected. Dashboard, incoming, outgoing/manual allocations, processing, expenses and attendance retain usable controls without page-level horizontal overflow.
- Detailed records and the original reports remain reachable. The test-created records are clearly named demonstration data; pre-existing user associations were not changed.


## Association editing and recoverable deletion — 8 October 2026

- Build: 0 warnings, 0 errors. **77 integration checks passed**. No pending model changes after the additive deletion-state migration.
- New checks cover metadata/schedule edits, added rounds, preservation of paid rounds, minimum installment amount, stale edit/delete rejection, recoverable installment/association deletion, exact monthly-summary removal/restoration, payment-history retention, blocked payment on deleted records, and shortening protection.
- Browser-tested a clearly named disposable association: changed its monthly defaults, applied changes to unpaid rounds, changed one installment to 120 due 12 October, recorded 10, deleted and restored that installment, and confirmed the 10 payment remained. Deleted the entire test association afterward and verified it remained recoverable in Trash. Other associations were not changed by this test.
