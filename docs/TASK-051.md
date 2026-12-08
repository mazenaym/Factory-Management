# TASK-051 — Chart of accounts, journal entries, automatic posting and general ledger

Implemented 8 December 2026 (Africa/Cairo). Requires TASK-050 (treasury).

## Scope

Double-entry accounting is added **next to** the operational modules, which stay the operational source of truth:
party ledger (`LedgerEntry`), inventory (`InventoryBatch` / `InventoryTransaction`), treasury (`CashTransaction`), worker advances
and payroll. Every posted business event also writes one balanced journal entry through one service, and the general ledger
(GL) must reconcile to the operational ledgers.

### Entities (`Models/Accounting`)

- **Account**: `Code` (unique digits, hierarchical: child code starts with the parent code), `NameAr`, `Type`
  (Asset / Liability / Equity / Revenue / Expense), `ParentId`, `IsPosting` (only posting/leaf accounts accept lines), `IsActive`,
  `IsSystem` (seeded or mapped: only the name can change). Normal balance is derived (`DebitNormal` = Asset or Expense).
- **JournalEntry**: `Number` (`JV-YYYY-NNNNNN` via `posting.Number`), `Date`, `Description`, `SourceType`
  (`JournalSourceType`: Opening, Sale, Purchase, Payment, Cheque, Expense, PayrollAccrual, PayrollPayment, Advance, Transfer,
  Sorting, Production, OpeningInventory, PartyOpening, CashOpening, Manual, Reversal), `SourceId`, `Status` (Posted / Reversed),
  `ReversalOfEntryId`, `OriginalSourceType` (for reversals), `RequestKey` (manual and cutover entries), `ReversalReason`.
- **JournalLine**: `AccountId`, `Debit`, `Credit` (decimal 18,6 so inventory and COGS match batch costs exactly), `PartyId`, `Description`.
  CHECK: exactly one side is positive. Balance (sum debit = sum credit) is enforced in `JournalPostingService.Post` and verified by tests
  and the integrity page.
- **AccountingSettings** (single row, `Id = 1`): `ActivatedOn` (null = accounting not active), `OpeningEntryId` and all system mappings
  (cash parent, bank parent, receivables control, payables control, inventory, COGS, sales revenue, sales returns, sales discounts,
  purchase returns, purchase discounts, salaries, overtime, **salaries payable**, employee advances, direct-production clearing,
  production overhead, default period operating expense, inventory loss / gain, opening equity, retained earnings, cheques in hand).
- `CashAccount.LinkedAccountId`: every cash/bank account has its own GL posting account under the cash (1101) or bank (1102) parent,
  created automatically when the treasury account is created (code = parent + 3-digit sequence; name follows the treasury name).
- **ExpenseCategoryAccount** (`ExpenseCategoryId` unique, `AccountId`): period-operating expense account per category (no row = default operating expense account). A separate table keeps the existing `ExpenseCategory` table unchanged.

### Seeded chart (migration)

`1` الأصول → `11` المتداولة (`1101` الخزائن، `1102` البنوك، `1103` العملاء، `1104` شيكات تحت التحصيل، `1105` المخزون، `1106` سلف العاملين، `1107` مدفوعات مقدمة)،
`12` الثابتة (`1201`–`1203`، `1209` مجمع الإهلاك) · `2` الخصوم (`2101` الموردون، `2102` أجور مستحقة، `2103` وسيط تكاليف التشغيل المباشرة، `2104`، `2105`، `2201`) ·
`3` حقوق الملكية (`3101` رأس المال، `3102` أرصدة افتتاحية، `3103` أرباح محتجزة، `3104` جاري المالك) · `4` الإيرادات (`4101` المبيعات، `4102` مردودات، `4103` خصم مسموح به، `4201`، `4202` أرباح جرد) ·
`5` تكلفة المبيعات والإنتاج (`5101` تكلفة المبيعات، `5102` مردودات المشتريات، `5103` خصم مكتسب، `5201` تصنيع عام غير موزع، `5202` خسائر جرد) ·
`6` المصروفات (`6101` أجور، `6102` إضافي، `6201` تشغيل عامة، `6202`–`6207`). All mappings are pre-filled and editable by Admin/Owner at `/Accounting/Settings`.

## Posting rules (`Services/JournalPostingService.cs`)

`JournalPostingService` is the single entry point. Operational services call it **inside their existing PostingService transaction**;
it never opens a transaction. A failure anywhere rolls back the operational records and the entry together.

| Event | Entry |
|---|---|
| Purchase | Dr Inventory (sum of new batch costs) / Cr Payables (party) |
| Payment with purchase / supplier payment / on account | Dr Payables (party) / Cr cash-or-bank GL of the paying treasury account |
| Sale | Dr Receivables (party) / Cr Sales revenue; Dr COGS / Cr Inventory at the **saved** `SalesBatchAllocation.Cost` |
| Customer receipt (incl. paid at sale) | Dr cash/bank / Cr Receivables (party) |
| Cheque Pending / Returned / Cancelled | no entry |
| Cheque Cashed | as a receipt or payment (`SourceType = Cheque`, `SourceId` = cheque) |
| Expense — PeriodOperating (and legacy unclassified) | Dr category account (or default 6201) / Cr cash/bank |
| Expense — SharedProductionOverhead | Dr Production overhead (unallocated, 5201) / Cr cash/bank |
| Expense — DirectProduction | Dr Direct-production clearing (2103) / Cr cash/bank |
| Sorting / production | Dr Inventory (outputs) / Cr Inventory (inputs) / Cr Direct-production clearing (`DirectCost`) |
| Opening inventory (OPN) | Dr Inventory / Cr Opening equity |
| Payroll finalized | Dr Salaries (net + advance deductions − overtime), Dr Overtime / Cr Employee advances (deductions), Cr Salaries payable (net) |
| Payroll paid | Dr Salaries payable / Cr cash/bank (net) |
| Worker advance | Dr Employee advances / Cr cash/bank |
| Transfer | Dr receiving account / Cr paying account |
| Cash opening balance, party created with an opening balance | Dr/Cr cash or control account / opposite Opening equity |

**Direct-production clearing.** The operation's `DirectCost` is already capitalized into the output batches, so the operation credits
the clearing account (an accrual). A DirectProduction expense is accepted by the existing classification rules only when it documents
cost **already inside** an operation (`ConfirmIncludedInOperationCost`, capped at the operation's undocumented direct cost); its entry
debits the clearing account, never inventory. Inventory is therefore debited once; the clearing balance is the operation cost not yet
documented by a paid expense. Tested: clearing returns to zero and Inventory GL = `SUM(InventoryBatch.RemainingCost)`.

**Sorting / production.** Discarded waste carries zero value (inputs = outputs + waste in KG; all input cost goes to outputs), so the
two inventory lines net exactly to the direct cost; there is no P&L effect.

**Payroll** posts at finalization (when advance deductions are applied) instead of at payment, so the advances account always equals the
outstanding advances; unpaid finalized sheets sit in Salaries payable (`2102`, an added mapping).

**Cheques in hand (1104)** is seeded and mapped but unused: the operational modules do not put pending cheques into the party ledger
or the treasury, so posting them would make receivables / cash disagree with their operational ledgers. Only cashing posts.

**Reversals.** Every existing cancellation (document cancellation, payment cancellation, expense / advance financial correction,
transfer cancellation) also calls `Reverse`: the live entry of the source gets `Status = Reversed` and a new `Reversal` entry with the
opposite lines and `ReversalOfEntryId` is posted (originals untouched). Manual entries are reversed from their entry page; automatic
entries only through their source's cancellation. One reversal per entry (filtered unique index).

## Cutover (`/Accounting/Activation`, Admin only)

- Pick `ActivatedOn` (≤ today and ≥ the latest business date already in documents, cash movements, party ledger, advances, expenses and
  paid payroll), preview, confirm. One opening entry dated `ActivatedOn`: each cash/bank `CurrentBalance`, Inventory =
  `SUM(RemainingCost)`, Receivables per customer ledger balance and Payables per supplier ledger balance (credit-balance parties on the
  opposite side of the same control account, with the party), outstanding advances, finalized unpaid payroll, balancing amount to
  Opening equity. Idempotent by RequestKey.
- Nothing before `ActivatedOn` is back-posted. After activation, operations dated before `ActivatedOn` are **rejected** (their balances
  are in the opening entry, so posting them would break reconciliation, and skipping them silently would too). Opening-type events
  (opening inventory, cash opening balance, party opening balance) dated earlier are posted at `ActivatedOn` against Opening equity.
- **Cancelling a pre-cutover document after activation** posts a `Reversal` entry by the normal rules (no original entry exists,
  `ReversalOfEntryId` null, `OriginalSourceType` + `SourceId` name the source), because the opening entry already contains it.
- Activation is one-way unless no entries beyond the opening entry exist; deactivating then reverses the opening entry.

## Screens (Finance policy; Employee has no access, no link and no costs)

Accounts → `المحاسبة العامة` (`/Accounting`), also a card on More (Admin/Owner only):

- `/Accounting` chart tree with balances (add child, edit, deactivate/activate). `/Accounting/Account` form.
- `/Accounting/Settings` system mappings and expense-category accounts. Control mappings are locked after activation.
- `/Accounting/Journal` list (date range, source, account, party, number; 50 per page) and `/Accounting/Entry/{id}` with source link,
  reversal links and print.
- `/Accounting/Manual` manual entry: live balance check in the browser (`wwwroot/js/journal.js`), validated again on the server
  (balanced, ≥ 2 lines, one side per line, 2 decimals, mandatory description, request key, date ≥ cutover, no control accounts:
  receivables, payables, inventory, cash/bank GL accounts, employee advances, salaries payable).
- `/Accounting/Ledger` account statement (date range, opening balance, running balance, drill-down to entry and source).
- `/Accounting/Integrity` reconciliation checks.

## Reconciliation checks (`AccountingService.Integrity`)

Total debits = total credits; no unbalanced entry; Receivables = sum of customer ledger balances; Payables = sum of supplier ledger
balances; Inventory = `SUM(RemainingCost)`; Employee advances = outstanding advances; Salaries payable = finalized unpaid payroll;
each cash/bank GL account = `CashAccount.CurrentBalance`. Differences are listed, never fixed.

## Migration

`20261208184558_AccountingGeneralLedger`

- Creates `Account`, `JournalEntry`, `JournalLine`, `AccountingSettings`, `ExpenseCategoryAccount`; adds nullable `CashAccount.LinkedAccountId`; check constraints, filtered unique indexes (one automatic entry per source, one reversal per entry and
  per reversed source, unique request key).
- Seeds the chart and the settings row (`ActivatedOn = NULL`), and one GL account per existing cash/bank account. No journal entry is
  created; populated databases upgrade without posting anything until an Admin activates accounting.
- Down refuses (`THROW 51061`) once journal entries exist or accounting was activated; otherwise drops the schema.

## Deployment

1. Back up the database.
2. `dotnet ef database update` (or deploy and let the existing migration step run).
3. Admin/Owner: review `/Accounting/Settings` (map expense categories), then Admin activates at `/Accounting/Activation` with a date
   on or after the last recorded operation, and checks `/Accounting/Integrity` shows zero differences.

## Tests

Executed 8 December 2026: clean build, `dotnet run --no-build -- --self-test` → **1,503 checks passed** (230 new TASK-051 checks; all previous checks still pass), `dotnet ef migrations has-pending-model-changes` → none. UI smoke on a disposable seeded database: every `/Accounting` screen renders, activation posts the opening entry and `/Accounting/Integrity` shows all zeros, the manual-entry balance check enables/disables posting correctly.


`Tests/Accounting/AccountingTests.cs` (registered in `FactoryFlowTests.Run`), two disposable databases:

- seed/mappings; no posting before activation; cutover preview, date rules, replay, opening-entry contents, back-dated rejection and
  rollback; purchase, payment at purchase, sale with COGS from saved allocations, receipt, supplier payment, cheque states, expenses by
  treatment and category mapping, production direct cost + clearing expense (no double count), sorting with waste, advance, payroll
  accrual with advance deduction and payment, transfer + cancellation, new bank account GL creation, late cash / party / inventory
  openings; reversal of post-cutover payment, sale and expense; reversal of pre-cutover sale and payment by normal rules; idempotent
  replay; rollback with no orphan entry; manual entry validation, replay and reversal; chart rules; one-way activation; 40 random mixed
  operations; reconciliation at zero after each stage;
- the TASK-049 cross-month scenario (`CrossMonthFactoryTests.Run`) run with accounting activated on 2026-08-01, followed by zero
  reconciliation; activate/deactivate on an empty database;
- Finance policy on the controller and Admin-only cutover actions (Employee blocked).

## Manual checks

1. Before activation: `/Accounting` shows the chart, `/Accounting/Journal` is empty after creating a sale.
2. `/Accounting/Activation` as Admin: preview totals balance; activate; `/Accounting/Integrity` all ✓.
3. As Owner: the activation link is hidden and `/Accounting/Activation` is denied.
4. Create a purchase with a payment, a sale, an expense, a transfer; open each entry from `/Accounting/Journal` and follow the source link.
5. Cancel the sale; the entry shows "معكوس بالقيد"; integrity still ✓.
6. Manual entry: the button stays disabled until debit = credit; post, then reverse it with a reason.
7. Try a purchase dated before the cutover: rejected with an Arabic message.
8. As Employee: `/Accounting` is denied and no menu link is shown.

## Known limitations

- No sales/purchase returns, discounts or inventory count adjustments exist operationally yet; their accounts are seeded and mapped only.
- No period closing / retained-earnings close, trial balance or financial statements (income statement, balance sheet) yet.
- Shared production overhead stays unallocated (no allocation policy approved), as in TASK-049.
- Saving-association payments are not part of the treasury or GL.
- Pending cheques are not journaled (see above); bank reconciliation does not post adjustments.
- Ledger rows for payments link to the entry; the entry page links to the party.
