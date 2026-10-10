# TASK-007 — Safe financial reversals

Expenses, worker advances, and association payments can now be reversed through
`FinancialCorrections/Reverse`. Links are available from expense and advance reports,
worker accounts, and association payment history. The page previews the original
amount and accepts a required reason and business date. Reversal is full; corrected
values are entered through a new operation after reversal.

`FinancialCorrection` stores a negative amount equal to the original amount, exactly
one original-record foreign key, the reason, and the effective date. `CreatedBy` and
`CreatedAt` capture the executing user and UTC execution time on the server. The
original amount, date, notes, and record remain preserved. Its row version is touched
to invalidate stale previews. Association installment and parent versions are also
updated when reversing a payment.

The correction and request fingerprint commit in the same serializable posting
transaction. Identical successful requests return the same correction ID. A different
payload or operation with the same key is rejected. A second reversal of the same
original with a new key is rejected, including concurrent requests. Unique filtered
indexes on each original foreign key independently enforce this rule in SQL Server.
A check constraint requires a negative amount, nonblank reason, and exactly one target.

Validation requires a matching original row version and a reversal date from the
original date through the current Cairo business date. Missing keys, missing targets,
invalid operation types, and reasons longer than 1,000 characters are rejected.
Deleted association records must first be restored. Reversals are restricted to the
Finance policy and use the application's automatic antiforgery validation.

Accounting behavior:

- Expense reports preserve both the original movement and the negative reversal,
  each selected by its own effective date. Dashboards and monthly account totals
  include the dated reversal, leaving earlier-period spending unchanged.
- Reversed advances have zero current outstanding balance and are excluded from
  worker balances and payroll generation/finalization. Original values and audit
  history remain visible in reports and worker accounts.
- Association paid totals use unreversed payments; reversal reopens the corresponding
  unpaid amount. A replacement payment can settle that balance. Soft deletion and
  restoration preserve the correction and do not reactivate reversed payments.
- Replaying original creation requests after reversal does not reactivate the original
  financial effect. Recent activity includes the reversal with its reason and user.

Advance safety limitation: direct reversal is refused if any amount has already been
deducted in payroll, if deduction records exist, or if a draft payroll claims an
advance deduction for that worker and applicable period. This task does not introduce
payroll correction or deletion; it prevents changing those dependent wage calculations.

Apply the included `FinancialCorrections` migration before running the updated app:

```powershell
dotnet ef database update
```

Validation: `./scripts/test.ps1` passed **252 checks** against an isolated SQL Server
database, with a clean build. Added coverage checks concurrent replay and duplicate
reversal prevention, database uniqueness, original-record preservation, server audit
identity, dates and stale previews, balance/report changes, creation replay after
reversal, payroll dependency protection and rollback, and association restoration.
The application database was not modified.
