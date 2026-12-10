# TASK-059 — Treasury payment types and full treasury coverage

Extends TASK-050 (treasury) and TASK-051 (general ledger). Nothing is rebuilt: `TreasuryService.Post` is still the only code that changes `CashAccount.CurrentBalance`, and every posting still runs inside `PostingService.Atomic/Idempotent`.

## 1. Account types and the method → account rule

`CashAccountType`: Cash = 1, Bank = 2, **VodafoneCash = 3**, **InstaPay = 4**. `PaymentMethod`: Cash, BankTransfer, Other, Cheque, **VodafoneCash = 4**, **InstaPay = 5**. Existing values are never renumbered.

The mapping lives in one place, `TreasuryService.AccountTypesFor(method)`:

| Method | Allowed account types |
|---|---|
| Cash (نقدي) | Cash |
| BankTransfer (بنك) | Bank |
| VodafoneCash (فودافون كاش) | VodafoneCash |
| InstaPay (إنستا باي) | InstaPay |
| Other | any active account |
| Cheque (شيك) | only through the cheque module; cashing accepts Bank or Cash |

Every payment/receipt form shows a method select and an account select filtered by this rule (`wwwroot/js/site.js`), with the default account of that type preselected. The server re-checks the pair, so a wrong-type account is refused even if the form is bypassed.

Account fields: name, type, `ProviderName`, masked `AccountReference` (a full phone/card number is refused), optional `DailyLimit` / `MonthlyLimit` (informational warning only), `OpeningBalance` through the existing Opening movement, `IsActive`, `AllowNegative`, optional `FeePercent` / `FixedFee` (Bank, VodafoneCash, InstaPay only; a Cash account cannot carry a fee). The first account of a type becomes its default.

Admin action «تغيير نوع حساب» (`/Treasury/ChangeType`) works only for an account with no movements, not default, not reconciled and without transfers; its GL account moves to the new parent.

## 2. Service fees

The box «تطبيق رسوم الخدمة» posts a **separate** `CashTransaction` (`Kind = Fee`, negative) with `ParentTransactionId` pointing at the primary movement. Fee = `Percent% × amount + FixedFee`, rounded to 2 decimals. With accounting active it posts Dr bank-fees expense (`AccountingSettings.BankFeesAccountId`, account 6207) / Cr the account's GL account (`JournalSourceType.TreasuryFee`). Cancelling or reversing the parent reverses its fee movement and its journal entry. A fee never counts as a second primary movement.

Supported on: customer/supplier payments, sales/purchase initial payments, expenses, worker advances, payroll payment, refunds, cheque cashing.

## 3. Cheques

All cheque rules are unchanged: Pending, Returned and Cancelled cheques change no debt, balance or GL; only cashing creates the payment, ledger entry and exactly one cash movement. **GL approach: no "cheques under collection" account** — pending cheques stay off the books, so all reconciliation checks remain at zero. Cashing asks for the account (Bank/Cash only), the date (not in the future, not before issue) and an optional fee; the movement description carries the cheque number.

`/Treasury/Cheques` («محفظة الشيكات»): incoming and outgoing cheques with status, due date, party, bank, amount and days to due; totals by status and by week/month (late cheques in a «متأخر» bucket); overdue highlight; one-click صرف / ارتداد / إلغاء; 50 per page. The treasury dashboard shows «شيكات تحت التحصيل» and «شيكات مستحقة الصرف» as informational totals outside the balances.

## 4. Movements screen

`/Treasury/Movements` («حركة الخزينة») lists every `CashTransaction`: filters by date range, account, account type, payment method, direction, kind, party, amount range and free text (reference, description, cheque number); in/out/net over **all** matching rows; 50 per page; each row links to its source; by-type totals; print layout; Excel export at `/Export/TreasuryMovements` (Finance). The daily summary and the account statement include the new types and fee rows; the dashboard shows balances by type.

## 5. Coverage audit

| Money event | Where it is created | Creates CashTransaction? |
|---|---|---|
| Customer receipt / supplier payment (`PartyPayment`) | `LedgerService.Record/Pay` | yes |
| Sale / purchase initial payment | `SalesService`, `PurchaseService` | yes |
| Expense payment | `ExpenseService` | yes |
| Payroll payment | `PayrollService.MarkPaid` | yes |
| Worker advance | `WorkerAdvanceService` | yes |
| Customer/supplier refund (return) | `ReturnPosting` | yes |
| Cheque cashing | `ChequeService.ChangeStatus` | yes |
| Transfer between accounts | `TreasuryService.Transfer` | yes (two legs) |
| Opening balance | `TreasuryService.AddOpening` | yes |
| Service fee | `TreasuryService.ApplyFee` | yes (Fee row) |
| Cancellation / reversal of any of the above | `TreasuryService.Reverse` | yes (Reversal row) |
| Commission payout | feature does not exist in this codebase | n/a |
| Installment collection | no separate flow; installments are association payments | see below |
| **Association installment payment** | `AssociationService` | **no — documented exception** |

**Exception — associations.** Association payments are informational: the module tracks installments, due dates and payout month but, as the README states, does not implement a cash-account ledger. The movements screen shows a notice saying so. If the factory starts paying associations from a till, record it as an expense.

`TreasuryReportService.Coverage()` reports every non-cancelled payment/expense/advance/payroll/transfer/refund/cashed cheque that lacks exactly one primary movement, orphan movements, fee rows without a parent, and any account whose cache differs from `SUM(CashTransaction)`. Reversal and Fee rows are excluded from the primary set. Tests fail if the report is not clean.

## 6. Migration and safety

Migration `TreasuryPaymentTypes` appends the enum values, new account columns, `ParentTransactionId`, filtered unique default indexes, and widens the check constraints (account type 1–4, transaction kind 1–13, journal source type 1–22; a Fee needs a parent and a negative amount). It creates GL parents 1108 «المحافظ الإلكترونية» and 1109 «إنستا باي», maps them and the bank-fees account in the settings, and creates and links a GL account for any existing treasury account lacking one — **without posting any entry**. Existing accounts keep their type, balance and defaults.

**Downgrade refuses** (error 51062) while any VodafoneCash/InstaPay account, Fee movement, TreasuryFee journal entry, Vodafone/InstaPay payment or expense, or fee/limit/provider value exists. Overdraft, RequestKey idempotency, serialized posting, reversal-on-cancel and the Finance-only access rule apply to the new types; Employee users cannot reach any treasury screen.

Fingerprints of old payment requests stay byte-identical: `PaymentFingerprint` wraps the payload only when an account or fee is chosen.

## 7. Tests

`Tests/Finance/TreasuryTypesTests.cs`: mapping for every method, each type receiving and paying, fee creation/reversal (operational and GL), cheque lifecycle into each account type and portfolio totals without balance impact, movements filters and all-row totals, coverage (including a deliberately broken case), GL linked accounts and reconciliation, balance = SUM(movements) after a random mixed sequence with cancellations, migration upgrade/downgrade on populated data, and Employee/Finance access.
