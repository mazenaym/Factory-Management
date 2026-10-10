# TASK-012 — Attendance corrections before payroll approval

Recorded attendance can be corrected from the daily roster, attendance report, or
worker account using `Attendance/Edit`. The command changes status, partial-day
fraction, overtime hours, and notes, with a required correction reason. Worker and
attendance date remain fixed.

Each successful correction appends an `AttendanceCorrection` containing the previous
and new values, reason, server execution user, and UTC execution time. The attendance
record retains its identity and creation audit. The page displays the latest 50
corrections; all history remains stored. `PayrollAttendanceCorrection` records the
before/after absence deduction, overtime, advance deduction, and net for each affected
draft payroll line.

Attendance and all affected draft payroll lines update atomically inside the shared
posting transaction. Recalculation uses the payroll's saved base wage and overtime
rate, current unreversed outstanding advances, and the existing manual adjustment.
It preserves the adjustment reason and rejects a negative resulting net amount.
Draft recalculation does not consume advances; deduction records are created only at
payroll approval. When overtime hours are unchanged, the saved overtime amount is
preserved, including for older drafts.

Present and absent states normalize the day fraction to one and zero. Partial days
must be strictly between them. Fractions and overtime support three decimal places;
overtime must be between zero and 24 hours. Missing reasons, invalid values, missing
targets, and no-op changes are rejected.

Original rowversion protects corrections from stale forms. On failure, the controller
preserves entered values and the original token. Successful requests are idempotent:
replay returns the original correction ID without another audit entry or recalculation;
changed payloads with the same key are rejected.

Any finalized or paid payroll covering this worker/day blocks correction. Approval
and correction share the posting lock, so concurrent requests either approve the
corrected draft or reject correction after approval. Approved attendance pages expose
history without an edit form. Finance authorization and automatic antiforgery
validation apply.

The migration adds the two audit tables and an overtime-rate snapshot to payroll
lines. Newly generated drafts capture the rate at generation. Existing lines use
the current worker rate if it reproduces recorded overtime, or a rate inferred from
recorded overtime and hours when those disagree; where no overtime hours exist, the
current worker rate is used. The correction page displays the draft's base wage and
overtime rate for review. An old historical rate was not previously stored and cannot
always be recovered exactly from rounded amounts.

Apply the included `AttendanceCorrections` migration before running the updated app:

```powershell
dotnet ef database update
```

Validation: `./scripts/test.ps1` passed **385 checks** with a clean build against an
isolated SQL Server database. Added coverage includes exact three-decimal audit data,
draft recalculation using saved wage/rate after worker edits, manual adjustments and
advance caps, rollback, idempotent and stale submissions, correction/approval races,
finalized/paid locks, standalone attendance, and report/history access. The application
database was not modified.
