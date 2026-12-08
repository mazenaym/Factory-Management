# TASK-050 — Treasury (cash and bank accounts) and bank reconciliation

Implemented 8 December 2026 (Africa/Cairo). General-ledger journal entries are out of scope (TASK-051).

## Scope

`PaymentMethod` used to be a label only. Money now lives in real accounts:

- **CashAccount** (`Models/Finance/CashAccount.cs`): name (unique), type Cash/Bank, bank name, short reference (never a full account/card number; 9+ consecutive digits are refused), active flag, `AllowNegative`, one default per type (filtered unique indexes), cached `CurrentBalance`.
- **CashTransaction** (`Models/Finance/CashTransaction.cs`): immutable signed movement ledger (positive = in, negative = out), `Kind` (Opening, CustomerReceipt, SupplierPayment, ExpensePayment, SalaryPayment, AdvancePayment, TransferIn, TransferOut, ChequeCashed, Reversal, Adjustment), description and nullable links to payment, expense, payroll, advance, transfer, cheque, reversed movement and reconciliation. Only `ReconciliationId` is ever updated.
- **CashTransfer** (`TRN-YYYY-NNNNNN` via `posting.Number`), with RequestKey, cancellation flag and reason.
- **BankReconciliation**: bank account, statement date, statement ending balance, Draft/Finalized, notes, difference reason, final difference, `FinalizedAt` (UTC) / `FinalizedBy`.

## Rules

- Every money event posts **exactly one** movement inside the posting transaction that already writes the payment/ledger/expense/payroll/advance: party payments (customer = in, supplier = out, including payments made with a purchase or sale), cheque cashing (`ChequeCashed`, linked to cheque and payment), expenses entered as paid (also purchase additional expenses), worker advances, payroll "mark paid" (one `SalaryPayment` for the sheet's net total; none when the net total is zero). Pending/returned/cancelled cheques create no movement.
- Account selection: a chosen account must be active and match the method (Cash → cash account, BankTransfer → bank account; cheque/other → any). Empty = default account of the method's type (cheque → default bank; advances/payroll → default cash). Payment, expense and advance forms filter accounts by method in the browser; the server re-validates.
- `CashAccountId`/`PaidFromAccountId` join the idempotency fingerprint **only when chosen**, so pre-treasury RequestKeys replay unchanged.
- Cancellation never deletes: cancelling a payment, reversing an expense or advance (financial corrections) and cancelling a transfer add `Reversal` movements linked by `ReversalOfTransactionId` (unique: one reversal per movement).
- `CurrentBalance` is changed only in `TreasuryService.Post`, under `PostingService` (serializable + `sp_getapplock`). Outgoing movements that would make the balance negative are rejected unless `AllowNegative`. This includes reversals and transfer cancellations (receiving leg first).
- Transfers: cash ↔ bank or bank ↔ bank, `TransferOut` + `TransferIn` in one transaction, idempotent by RequestKey.
- Opening balance (`رصيد افتتاحي`): one per account, dated strictly before the account's first movement; may be negative.
- Account deactivation requires a zero balance, a non-default account and no open reconciliation draft. Type cannot change once the account has movements.
- Reconciliation: bank accounts only; one draft per account; statement date after the last finalized one. Book balance = movements up to the statement date. Cleared balance = movements cleared by finalized reconciliations plus this draft. Difference = statement balance − cleared balance; finalizing requires 0 or a written reason (stored with the difference). Finalized reconciliations lock their movements. A drafted reconciliation may be discarded (marks released; drafts are working papers, not postings).
- Cancelled/reversed items: a later reversal of a locked movement is a new uncleared item. A movement and its reversal that never reached the bank can be cleared together ("تسوية مع العكس"); items that did reach the bank are cleared one by one.

## Migration

`20261208175937_TreasuryAndBankReconciliation`

- Creates the four tables, nullable `Payment.CashAccountId`, `Expense.PaidFromAccountId`, `WorkerAdvance.PaidFromAccountId`, `Payroll.PaidFromAccountId` and `Payroll.PaidDate`, check constraints and indexes.
- Inserts `الخزنة الرئيسية` (Cash) and `البنك الرئيسي` (Bank), both default and `AllowNegative = 1`.
- Backfills one movement for each non-cancelled payment (cashed cheques as `ChequeCashed`), unreversed expense, unreversed advance and paid payroll (dated the period end), choosing the default account by method; sets cached balances. No opening balance is invented. Legacy rows are **not updated**, so their evidence and rowversions are unchanged; the account is recorded on the movement.
- Down refuses (`THROW 51060`) when treasury data cannot be rebuilt by the backfill: extra or edited accounts, transfers, reconciliations, cleared items, opening/transfer/reversal/adjustment movements or a non-default account choice. Otherwise it drops the treasury schema.

## Screens (Finance policy: Admin/Owner only)

Accounts → `الخزنة والبنوك` (`/Treasury`) and `التسوية البنكية` (`/Reconciliations`); also a card on More and a balances card on the Admin/Owner dashboard.

- `/Treasury` balances and totals by type; create/edit (`/Treasury/Edit`), activate/deactivate.
- `/Treasury/Statement/{id}?from&to`: opening, running and closing balance, source document links, print button.
- `/Treasury/Transfer`, `/Treasury/Transfers` (cancel with reason), `/Treasury/Daily?date` (in/out by kind and by account), `/Treasury/Opening`.
- `/Reconciliations` start + history; `/Reconciliations/Details/{id}` book/cleared/statement/difference, items, clear/unclear, pair clear, finalize, discard draft, uncleared summary.
- Existing forms: payment (account select filtered by method), cheque status (receiving/paying account when cashed), expense (account under payment details), advance (paying account), payroll details (paying account before "تأكيد دفع الأجور").

Employees remain read-only for inventory and never see these screens: both controllers carry `[Authorize(Policy = "Finance")]`; the dashboard card is in the Admin/Owner-only Home view.

## Deployment

```powershell
dotnet build
dotnet ef database update
```

Back up the database first. Afterwards, enter each account's real opening balance on `/Treasury/Opening` (dated before its first movement) and review the default accounts' `AllowNegative` setting.

## Tests

`Tests/Finance/TreasuryTests.cs` (registered in `FactoryFlowTests`), 71 checks, in disposable databases:

- each payment type, chosen-account payment, cheque cashing, expense, advance and payroll creates exactly one movement; pending/returned/cancelled cheques none; cheque cannot be cashed twice;
- cancellations and expense reversal create linked reversals; balance cache equals `SUM(CashTransaction)` after every phase and after a 60-step seeded random sequence of payments, transfers and cancellations;
- overdraft rejection, concurrent withdrawals from separate contexts (one succeeds), failed transfer leaves nothing, transfer cancellation and its overdraft guard, idempotent replay and changed-payload rejection for transfers and payments;
- opening-balance rules, unique names, full-number rejection, deactivation rules, statement and daily summary totals;
- reconciliation: bank-only, one draft, difference logic, finalize requires reason when difference ≠ 0, finalize lock, statement-date ordering, reversal pairs, history;
- authorization: Finance policy on both controllers, Finance policy excludes Employee;
- migration: upgrade of a populated pre-treasury database (payments incl. cancelled, cashed and pending cheques, expenses incl. reversed, advance, paid and draft payroll), backfill counts/accounts/signs/balances, untouched legacy rowversions, allowed clean downgrade, re-upgrade, refused downgrade after an opening balance.

Full run: `dotnet run --no-build -- --self-test` → **1,273 checks passed**, exit code 0, no pending model changes.

## Manual checks

1. Log in as Admin: Accounts → الخزنة والبنوك shows two default accounts with balances equal to history.
2. Record a customer cash collection and a supplier bank transfer; switch the method and confirm the account list filters; check both statements.
3. Cash a pending cheque into a chosen account; return another and confirm no movement.
4. Add an expense paid by bank, then reverse it from its details page; the statement shows the original and the reversal.
5. Create a strict account (no negative), add an opening balance, try to transfer more than the balance (rejected), transfer less, cancel it.
6. Open the daily summary and the dashboard card; print a statement.
7. Start a reconciliation for a bank account, clear items until the difference is 0, finalize, then try to unmark (blocked).
8. Log in as Employee: `/Treasury`, `/Reconciliations` are denied and the dashboard is not shown.

## Assumptions

- Payments with method Other default to the cash account; cheques default to the bank; advances and payroll default to cash.
- Backfilled payroll movements are dated on the period end (legacy rows have no payment date).
- Purchase/sale "paid now" amounts and purchase additional expenses use the default account of their method (no account select on those forms yet).
- Reversal movements are dated today, or on the correction date for expense/advance reversals.

## Known limitations

- Saving-association payments and payouts are not yet routed through treasury accounts.
- There is no "unpay payroll" operation in the system, so no payroll-payment reversal path exists yet.
- Cheque-cashing settlements remain non-cancellable (existing rule), so they never reverse.
- `Adjustment` kind is reserved; there is no manual adjustment screen.
- The statement shows the full chosen range without pagination (intended for printing).
- Browser/HTTP verification of the new screens was not run in this task; views compile and services are covered by database tests.
