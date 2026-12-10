# TASK-055 — Sales returns and purchase returns

Implemented 8 December 2026 (Africa/Cairo). Builds on TASK-051 (journal), TASK-052 (period guard), TASK-053 (stock control)
and TASK-054 (net line totals / discounts). TASK-050 (treasury) provides the refund accounts.

## Scope

Real return documents (credit notes for sales, debit notes for purchases) next to the existing "cancel = reversal" mechanism.
A return is a legitimate business event on a **finalized** document; it may be partial and repeated. Cancelling a document is
still the tool for mistakes.

### Data
- `DocumentKind` gains `SaleReturn = 7` and `PurchaseReturn = 8` (appended; existing values unchanged).
  `JournalSourceType` gains `SalesReturn = 20`, `PurchaseReturn = 21`; `CashTransactionKind` gains `ReturnRefund = 12`.
- A return is a `MaterialDocument` (Kind `SaleReturn` / `PurchaseReturn`, numbers `SRT-YYYY-nnnnnn` / `PRT-YYYY-nnnnnn` from
  `posting.Number`) with one `MaterialDocumentLine` per returned line: `Quantity`, `UnitPrice` = original **net** unit price
  (line net total ÷ quantity, 6 places), `Total` = credited / debited value.
- Side tables (1:1, so older schemas used by upgrade tests never see new columns on `Documents` / `DocumentLine`):
  - `DocumentReturn` (per return): `DocumentId` (unique), `OriginalDocumentId`, `Reason` (enum) + `ReasonText` (required),
    `RefundAmount`, `RefundCashAccountId`, `RefundTransactionId`.
  - `DocumentReturnLine` (per return line): `DocumentLineId` (unique), `OriginalLineId`, `Condition` (Good / Damaged), `Cost`, `Note`.
  - `ReturnAllocation`: which batch (and, for sales, which `SalesBatchAllocation`) a return line used, quantity and cost.
- Check constraints: reason 1–7 with text, refund columns all-or-nothing, condition 1–2, positive quantities, non-negative costs;
  all FKs restrict-delete; unique indexes on the 1:1 keys and the refund transaction.
- Return reasons: مشكلة جودة، صنف خاطئ، كمية زائدة، تلف أثناء النقل، طلب الطرف، خلاف على السعر، أخرى.

### Sales return rules (`SalesReturnService`, `/SalesReturns`)
- Only against a **finalized** sale; return date ≥ sale date, not in the future, inside an open fiscal period.
- Per line: quantity ≤ original quantity − quantity already returned by finalized returns (cancelled returns free their quantity).
- Value: original net unit price including its share of line/document discount (TASK-054). A partial return is
  `Money(line net × kg ÷ line kg)`; the return that brings a line to fully returned takes the residual, so a fully returned
  line credits exactly its original net total.
- **Allocation order (documented rule): LIFO over the sale's allocations** — the last batch the FIFO sale consumed is returned
  first. Each allocation's returned cost = `UnitCost × kg` (6 places, toward zero); the return that empties an allocation takes
  its remaining saved cost, so allocation cost is returned exactly.
- Condition per line:
  - **Good** → back into the **original batch** (it always exists; batches are never deleted): `AvailableKg` and `RemainingCost`
    increase at the saved allocation cost, with a normal movement on the return document. `BatchLineage` / `BatchOrigin` unchanged.
  - **Damaged / unusable** → no stock movement; the saved cost is recorded on the return line and recognized as a loss.
- Customer ledger: one negative `LedgerEntry` (credit note). If the invoice was already paid the credit stays on the account.
- Optional refund from a treasury account (cash or bank transfer): allowed only up to the customer's credit balance after the
  return; money out (`ReturnRefund`), ledger `+refund`.

### Purchase return rules (`PurchaseReturnService`, `/PurchaseReturns`)
- Only against a **finalized** purchase; same date / period rules.
- Quantity ≤ original − already returned **and** ≤ the original batch's `AvailableKg`. Goods already sorted, produced or sold
  cannot be returned; the Arabic message names the batch and lists the documents (kind + number + KG) the stock moved to.
- Stock leaves the purchase line's own batch at the batch's proportional cost (`InventoryService.Consume`, last kg takes the residual).
- Supplier ledger: one negative entry (debit note) at the original net price. Optional refund receipt into a treasury account
  (money in, ledger `+refund`), allowed only up to the supplier's debit balance after the return.
- Condition is always Good (Damaged is rejected).

### Cancellation of a return
- With a reason (≤ 1000 chars) and the row version shown on the page (optimistic concurrency).
- Allowed only if every batch touched by the return has no later movement (the restored / removed stock has not moved since).
- Reversing records only: reversal stock movements, reversing ledger entries dated today, a reversal treasury movement for the
  refund, and a reversal journal entry; the original rows stay. Period rules as for any cancellation.
- Original documents: a sale/purchase with a live (finalized) return cannot be cancelled; cancel the return first. A purchase whose
  only later movements are a *cancelled* purchase return can be cancelled again.

### Journal (`JournalPostingService.DocumentLines`)
- Sales return: Dr Sales returns (`SalesReturnsAccountId`) / Cr Receivables at the credited net value (no VAT);
  good goods Dr Inventory / Cr COGS at the saved allocation cost; **damaged goods Dr Inventory loss / Cr COGS** at the saved cost
  (the cost leaves COGS and is shown as a loss); refund Dr Receivables / Cr cash or bank GL.
- Purchase return: Dr Payables at the debited net value / Cr Inventory at the batch cost removed; the difference (rounding or a
  batch cost changed by adjustments) goes to `PurchaseReturnsAccountId`; refund Dr cash or bank GL / Cr Payables.
- One entry per return (source types 20/21); cancellation posts the linked reversal. Inventory, receivables, payables and every
  cash account reconcile at zero (tested).

### Reports and screens
- "إنشاء مرتجع" on sale and purchase details (prefilled lines with original, already returned and maximum KG; purchases show the
  batch and its available KG). Sale/purchase details show returned and net KG per line, the returns list, and the remaining
  amount net of returns; the sale cost summary shows returns, net revenue, net cost and net margin.
- Return list (search by number / original / party, date range, 50 per page), return details (lines, condition, batches,
  costs, refund, print, cancellation), and the returns report (`/SalesReturns/Report`, `/PurchaseReturns/Report`: period, party,
  item, reason; sales vs returns vs net, returned KG and cost, damaged loss, refunds, totals by reason). Links on `/Reports` and `/More`.
- Profitability report (`ProfitabilityReportService`): finalized sales returns are negative portions **on the return date**
  (revenue at the credited value, cost at the saved allocation cost, also through batch source evidence); totals add
  "إيراد المبيعات قبل المرتجعات", "مرتجعات المبيعات", "تكلفة المرتجعات المخصومة من COGS", "منها تكلفة مرتجعات تالفة (خسارة)".
- Sales report (`/Reports?type=Sale`) summary: sales, returns and net revenue/cost for the same period/party/item filter.
- Profit consistency panel: operational COGS subtracts returned cost; cancelled returns and their reversals are a separate item,
  so returns never change the residual. Fixed alongside: GL revenue in the panel is now net of the sales-discounts account
  (TASK-054 posts sales gross), so discounted sales no longer leave a residual.
- Party statements: return entries show their own description and link to the return; the sales/purchases metric excludes
  returns and a separate "المرتجعات" metric appears. Aging applies the credit automatically (unchanged logic).
- Traceability: batch movement tables list return movements with their kind; return details link every batch.

### Authorization
- Both controllers are `[Authorize(Policy = "Finance")]` (Admin/Owner). Employee has no access to returns, their values, costs,
  reports or refunds; the batch page shows only the return number/kind in its movement list, as for any movement.
- Every POST is anti-forgery protected (global filter) and binds the explicit `CreateReturnViewModel` (party, prices and costs
  always come from the original document).

## Rules reused
- `PostingService.Idempotent(RequestKey, "SalesReturn"/"PurchaseReturn", fingerprint, …)` for creation (quantities and refund in
  the fingerprint are normalized with `G29`); `PostingService.Atomic` for cancellation. No custom transaction or locking.
- `posting.Number("SRT"/"PRT", date)`, `Rules.Require` / `BusinessException` (Arabic), `RowVersionGuard`, `PeriodGuard`,
  `TreasuryService.Resolve/Post/Reverse`, `InventoryService.Consume/ReverseMovements` and the new `InventoryService.Restore`.

## Migration
`20261208202220_SalesAndPurchaseReturns`
- Creates `DocumentReturn`, `DocumentReturnLine`, `ReturnAllocation`; widens `CK_JournalEntry_SourceType` to 1–21 and
  `CK_CashTransaction_Kind` to 1–12. No existing column changes; a populated database upgrades unchanged.
- Down refuses (THROW 51080) when any return document, return row, return journal entry or refund movement exists; otherwise it
  drops the tables and restores the old constraints.

## Deployment
```powershell
dotnet build
dotnet ef database update
dotnet run --no-build -- --self-test
```
Back up the database first. No configuration or seed changes. Existing data needs no backfill.

## Tests (`Tests/Returns/ReturnTests.cs`, registered in `FactoryFlowTests`)
Partial and multiple returns; replay and changed-payload rejection; LIFO multi-batch return (good and damaged); over-return,
return before the sale date, empty and reason-less returns rejected; return after the original was cancelled rejected; sale
with live returns cannot be cancelled; profitability (material and source sections), sales-report and returns-report numbers after
returns; cancellation (stale version rejected, reversing records, freed quantity, blocked once restored stock moved);
refunds (refused without a credit balance, above the return value; cash out / in and reversal on cancellation);
purchase return blocked when stock was consumed (message names the batch and the sale), multiple purchase returns emptying a
batch, damaged condition rejected, multi-line rollback leaving no document or request key, purchase cancellation after its return
was cancelled; cross-month sale/return; GL with accounting activated (sales returns, inventory loss, COGS fully reversed, every
reconciliation check and the gross-profit consistency residual at zero with discounted sales and returns, before and after cancellations); concurrent purchase
return vs sale of the same batch (exactly one wins, stock reconciles); populated-database upgrade, allowed empty downgrade and
refused downgrade with returns. Cached batch balances are reconciled with the movement ledger after every stage.

## Manual checks
1. Post a sale of an item spread over two batches; open it and press "إنشاء مرتجع"; return part as Good and part as Damaged.
2. Check the batch pages (Good KG back in the last batch first), the customer statement (credit note) and the sale page
   (returned / net KG, returns list, remaining amount).
3. Try to return more than the remaining KG → Arabic error; cancel the original sale → refused while the return is live.
4. On a paid sale, return with a refund; check the cash account statement ("رد / استرداد مرتجع").
5. Post a purchase, sell part of its batch, try to return more than the remainder → message names the batch and the sale.
6. Cancel a return (reason) → reversal rows; sell from the restored batch first and confirm cancellation is then refused.
7. With accounting active, open `/Accounting/Integrity` → all differences zero; `/FinancialReports` profit consistency residual zero.
8. Open `/SalesReturns/Report` and `/PurchaseReturns/Report` with period / party / item / reason filters; print.
9. Sign in as Employee → `/SalesReturns`, `/PurchaseReturns` and the report are forbidden.

## Known limitations
- No tax/VAT handling (none exists in the system).
- A damaged sales return cannot later be "repaired" into stock; record an inventory adjustment or opening balance instead.
- Sales return LIFO order is fixed; the user cannot choose the batch.
- Purchase returns cannot be made from a batch's derived outputs (sorted/produced batches) — only from the purchase batch itself.
- A refund is posted only together with its return (one account). Refunding an existing credit later, without a new return,
  is not supported yet; the credit stays on the party account and is used by later invoices.
- Sales return COGS uses the saved sale allocation cost, not the batch's current unit cost (by design, so profit is consistent).
