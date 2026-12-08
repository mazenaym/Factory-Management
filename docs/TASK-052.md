# TASK-052 — Fiscal years, period closing and financial statements

Implemented 8 December 2026 (Africa/Cairo). Requires TASK-051 (chart of accounts, journal, general ledger).

## Scope

1. **Fiscal years and periods** (`Models/Accounting`)
   - `FiscalYear`: `Name`, `StartDate`, `EndDate`, `Status` (Open / Closed), `ClosedAt` / `ClosedBy`, `ClosingEntryId` (the live year-end entry).
     Years are calendar years; a new year must start the day after the previous one ends (no overlaps, no gaps; unique start/end dates).
   - `FiscalPeriod`: 12 monthly periods generated with the year (`Number` 1–12, `Name` `yyyy/MM`), `Status` Open / Closed / Locked,
     `ClosedAt` / `ClosedBy`.
   - `PeriodStatusLog`: append-only audit of every change (year created, period closed / reopened / locked / unlocked, year closed / reopened):
     who and when (`CreatedBy` / `CreatedAt` UTC), from → to, reason (required for reopen, unlock and year reopen — DB check constraint),
     and the closing / reversal entry.
   - `JournalSourceType.YearClosing = 18` (SourceId null; linked from `FiscalYear.ClosingEntryId`).
2. **PeriodGuard** (`Services/PeriodGuard.cs`) — the single date check:
   - `Require(date)` throws an Arabic `BusinessException` when the date belongs to a Closed/Locked period or to no fiscal year.
   - `RequireOriginal(date, what)` for cancellations / reversals / corrections: rejects when the **original** record sits in a closed
     period, with guidance to post a correction in the current open period.
   - Enforced once accounting is activated (the cutover seeds the fiscal years). Dates before the cutover are checked at the cutover
     date (opening-type events are posted there; everything else back-dated is already rejected by TASK-051).
   - Called from `JournalPostingService` (every automatic entry via `Gate`, every `Post` — manual, opening, reversals — and every
     `Reverse`, which also checks the original entry's period) **and** from every business entry point, inside the existing
     PostingService transaction: purchases, sales, sorting / production, payments (direct, at invoice time), cheque cashing, expenses,
     payroll finalize / pay, worker advances, transfers and transfer cancellation, cash opening balances, opening stock, customer /
     supplier opening balances, document cancellation, payment cancellation, expense / advance financial corrections, manual entry
     reversal.
3. **Closing** (`Services/FiscalService.cs`, `/Fiscal`)
   - Close a period (Finance = Admin/Owner): only after it has ended and only in order (no earlier open period).
   - Lock a closed period (Admin). Reopen a closed period / unlock a locked period (Admin, reason required, logged).
   - Create the next fiscal year (Finance), at most one year ahead.
   - **Year-end wizard** (`/Fiscal/CloseYear/{id}`, Finance): checks (accounting active, year ended, previous year closed, all periods
     closed except the last), previews the closing entry, then posts **one** entry dated on the year end that zeroes every revenue and
     expense account into Retained earnings (`AccountingSettings.RetainedEarningsAccountId`), locks all periods and marks the year
     Closed. Idempotent by RequestKey. Balance sheet accounts are continuous, so next year's opening balances need no entry.
   - **Reopen year** (Admin, reason, RequestKey): deletes nothing — marks the closing entry Reversed, posts a linked reversal entry
     (`OriginalSourceType = YearClosing`), returns the periods to Closed and the year to Open. The next year must be open first.
4. **Reports** (`/FinancialReports/*`, Finance policy, Arabic RTL, print-friendly; each view model is plain data and each table carries
   `data-export-table` for the TASK-059 Excel export):
   - **Trial balance** (`ميزان المراجعة`): date range, fiscal period or fiscal year; opening Dr/Cr, movement Dr/Cr, closing Dr/Cr; hide
     zero rows; posting accounts only or with parent roll-up; optional "before year-closing entry"; totals from posting accounts with a
     red warning if they do not balance. Each row drills to the account statement (`/Accounting/Ledger`) or, for a parent, to the
     general ledger report filtered by code prefix.
   - **Income statement** (`قائمة الدخل`): sales, sales returns/discounts (mapped accounts, when they have balances), net sales, cost of
     sales (expense accounts under the top-level header of the COGS account — includes unallocated overhead and inventory losses),
     gross profit, other revenue, operating expenses by account, net profit; comparison column (previous period of the same length —
     whole months compare with the preceding months — or same period last year); % of net sales. Year-closing entries and their
     reversals are excluded, so a closed year still shows its result.
   - **Balance sheet** (`الميزانية العمومية`) as of a date: assets, liabilities, equity plus unclosed current-period profit (revenue and
     expense balances not yet closed); red integrity warning when assets ≠ liabilities + equity + profit. No cash-flow statement.
   - **General ledger report** (`دفتر الأستاذ العام`): every posting account with a balance or movement (optionally a code prefix),
     opening, lines with running balance, closing; 50 accounts per page; drill to entry and source.
   - **Profit consistency panel** (`مطابقة الربح`): GL gross profit (sales revenue − COGS accounts) vs. the existing sales-COGS gross
     profit rule (finalized sales by document date at saved allocation cost), reconciled by: sale entries of documents cancelled later,
     cancellation reversals inside the range, manual/other entries on the two accounts, and pre-cutover sales. The unexplained residual
     must be zero (tested). The existing profitability reports are unchanged; the panel notes that, once GL is active, the income
     statement supplements their "unavailable" operating result.
5. **Dashboard**: Admin/Owner and accounting activated only — current fiscal period net profit (GL) and cash position (sum of the
   cash/bank GL accounts), each linking to the statement.

Navigation: `/Fiscal` and `/FinancialReports/TrialBalance` from the accounting nav, the statements nav and the Reports page (all Finance
only; Employee sees no link and is denied by policy).

## Rules kept

- All mutations go through `PostingService.Atomic` / `Idempotent` (Serializable + `sp_getapplock "FactoryPosting"`); the guard runs
  inside the same lock, so closing and posting serialize (tested with concurrent postings). Document numbers via `posting.Number`.
- No hard delete: reopening reverses; posted entries are never edited.
- Explicit input models (`PeriodReasonInput`, `YearCloseInput`), global anti-forgery validation, Finance policy on both controllers,
  Admin role on lock / unlock / reopen / reopen year.

## Migration

`20261208185649_FiscalPeriodsAndFinancialStatements`

- Creates `FiscalYear`, `FiscalPeriod`, `PeriodStatusLog` (FKs restrict delete, unique indexes on dates / names / (year, number), check
  constraints on dates, statuses, closed state, action and reason) and widens `CK_JournalEntry_SourceType` to 1–18.
- Data: when accounting is already activated, seeds the fiscal year of `ActivatedOn` and every later calendar year up to today
  (Cairo) or the latest journal date, each with 12 open periods and a `YearCreated` log row. Nothing is closed; no entry is posted.
- Down refuses (`THROW 51062`) once any period/year was closed, any status change beyond creation was logged, or a year-closing entry
  (or its reversal) exists; otherwise drops the tables and restores the old check constraint.

## Deployment

1. Back up the database.
2. `dotnet ef database update` (or deploy and let the existing migration step run).
3. Admin/Owner: open `/Fiscal`, confirm the current year exists (create next year before 1 January each year), close each month after
   reviewing `/FinancialReports/TrialBalance?periodId=…`. Year end: run the wizard after December's review.

## Tests

`Tests/Accounting/FiscalPeriodTests.cs` (registered in `FactoryFlowTests.Run` after the TASK-051 tests), disposable databases:

- seeding at activation (years, 12 periods, contiguity, log), next-year creation rules, no-fiscal-year rejection;
- closing order / end-date rules; a closed period rejects purchase, sale, sorting, production, payment, expense, advance, transfer,
  opening stock (incl. pre-cutover date), cash opening, party opening, manual entry; cancellations of a document (and a pre-cutover
  document), payment, transfer, expense correction, advance correction and manual reversal are rejected with guidance; nothing is
  written; today-dated cheque cashing, payroll finalize and cancellations are rejected when the current period is closed;
- lock / unlock / reopen with reasons and log, repost and cancel after reopening;
- year-end wizard checks, closing entry zeroes all P&L accounts, net profit = income statement, replay, locked periods, balance sheet at
  year end, pre-closing trial balance, reopen year (reversal, nothing deleted) and re-close;
- trial balance totals and parent roll-up, balance sheet equation, profit consistency residual zero at every stage and after the
  TASK-049 cross-month scenario; income statement monthly comparison;
- concurrency: period closing racing three postings for three months — no entry lands in a period after it closed;
- dashboard snapshot cash = treasury balances; GL integrity still zero;
- migration upgrade of an activated TASK-051 database, downgrade drop when untouched and refusal after closing;
- Finance policy on both controllers, Admin-only actions, anti-forgery kept.

Executed 8 December 2026: clean build, `dotnet run --no-build -- --self-test` → **1,733 checks passed** (230 new TASK-052 checks; all previous checks still pass), `dotnet ef migrations has-pending-model-changes` → none. The views compile with the build; they were not clicked through in a browser.

## Manual checks

1. Activate accounting (or upgrade an activated database): `/Fiscal` shows the year(s) with 12 open periods.
2. Close last month; create a purchase dated in it → Arabic rejection. Cancel a sale of that month → rejection with guidance.
3. As Admin: reopen the month with a reason → the log shows it; post the purchase; close again.
4. `/FinancialReports/TrialBalance?periodId=…` balances; toggle hide-zero / posting-only; click an account → account statement.
5. `/FinancialReports/IncomeStatement` with "previous period" and "same period last year"; percentages of net sales.
6. `/FinancialReports/BalanceSheet` balances (no red warning).
7. `/FinancialReports/Consistency` shows a zero residual.
8. After the year ends: `/Fiscal/CloseYear/{id}` → checks, preview, confirm; P&L accounts are zero, retained earnings hold the result.
   As Admin reopen the year with a reason → reversal entry, year open.
9. As Owner: lock / reopen / unlock / reopen-year buttons are hidden and the actions are denied. As Employee: no links, all denied.
10. Dashboard (Admin/Owner, accounting active) shows the current period net profit and cash position.

## Assumptions

- Fiscal years are calendar years (January–December) with monthly periods; the first year is the calendar year of the cutover.
- Period closing applies only after accounting activation; before it nothing is posted to the GL, so nothing is guarded.
- Closing is allowed only after the period has ended and in chronological order; reopening is not order-restricted.
- Owner (Finance) can close periods and run the year-end wizard; only Admin can lock, unlock, reopen periods and reopen years.
- Savings-association payments (not in treasury or GL) and draft payroll generation/adjustment (no money posted) are not guarded.

## Known limitations

- Next year is not created automatically: after 31 December postings are rejected until Finance creates the year (`/Fiscal`).
- No cash-flow statement (by design); no consolidated/multi-currency reporting.
- Excel export is prepared (plain view models, `data-export-table`) but delivered by TASK-059.
- Sales returns/discounts appear only if those mapped accounts carry balances (no operational returns module yet).
- Retained earnings must stay mapped to an active posting equity account for the year-end entry.
