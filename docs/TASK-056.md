# TASK-056 — Quotations, sales orders, purchase orders and partial fulfilment

Implemented 10 December 2026 (Africa/Cairo). Builds on TASK-054 (discounts, payment terms, price lists), TASK-053 (stock) and
TASK-055 (returns keep working on invoices that came from orders).

## Principle

Quotations and orders are **agreements, not postings**. They never create stock movements, ledger entries, cash movements, payments
or journal entries (tested by comparing row counts before and after). Only the invoice / receipt that is later posted through the
existing `SalesService` / `PurchaseService` has accounting and stock effects, and it is validated against stock, FIFO and the
fiscal period at posting time. Orders do **not** reserve stock.

## Data (migration `20261209222545_OrdersQuotationsAndFulfilment`)

- `Orders` (one TPH table, discriminator column `Kind`): `Quotation` (QTN), `SalesOrder` (SO), `PurchaseOrder` (PO) with `Number`
  (`QTN-YYYY-nnnnnn` …, from `posting.Number`), `RequestKey` (unique), `Date`, `PartyId`, `ExpectedDate` (orders), `ValidUntil`
  (quotation), `PaymentTermId`, `PriceListId` (the list the prices came from), `Notes`, `Status`, `GrossTotal`, `LineDiscountTotal`,
  `DocumentDiscountAmount`, `Total` (NET), `CloseReason`. `SalesOrder.QuotationId` and `Quotation.ConvertedSalesOrderId` are unique
  (a quotation converts once).
- `OrderLines`: `ItemId`, `OrderedKg`, `UnitPrice`, `DiscountPercent`/`DiscountAmount`, `DocumentDiscountShare`, `Total` (net, TASK-054).
- `OrderChangeLog`: every action and edit (action, field, old / new value, reason, user, time, optional line).
- `DocumentLineOrderLink` (1:1 side table on the document line): `SalesOrderLineId` / `PurchaseOrderLineId`, exactly one set. It is a
  side table, not a column on `DocumentLine`, so older schemas used by upgrade tests never see new columns on that table.
- `OrderSettings` (single row, seeded 0): `OverDeliveryTolerancePercent`.
- Check constraints: status allowed per kind, totals identity (`Total = Gross − line discounts − header discount`), dates
  (`ValidUntil`/`ExpectedDate` ≥ `Date`), reason required for Rejected / Cancelled, positive quantities, one-of-two link ids. All FKs restrict.
- Downgrade of the migration is refused (`THROW 51071`) once any quotation / order / link exists.

Fulfilled quantity is **never stored**: it is `SUM(DocumentLine.Quantity)` over the links whose document is `Finalized`
(cancelled invoices drop out automatically). Returns do not reduce the delivered quantity (a return is a separate business event).

## Status machines (enforced in `OrderService`, never by a form field)

| Kind | Transitions |
|---|---|
| Quotation | Draft → Sent → Accepted \| Rejected \| Expired; Accepted → Converted |
| Sales / purchase order | Draft → Confirmed \| Cancelled; Confirmed → PartiallyFulfilled \| Fulfilled \| Cancelled \| Closed; PartiallyFulfilled ↔ Confirmed / Fulfilled, → Closed; Fulfilled → Closed |

- User actions: Send, Accept, Reject (reason), Confirm, Cancel (reason), Close (reason when quantity remains). PartiallyFulfilled /
  Fulfilled / back to Confirmed are **system** moves done by `OrderService.Refresh` inside the posting transaction.
- **Expiry**: a *Sent* quotation whose `ValidUntil` is before today becomes *Expired* automatically whenever the quotation screens,
  dashboard or an action read it (persisted, audited as `AutoExpire`). Sending a quotation whose validity has passed is rejected.
  An Accepted quotation never expires; Expired, Rejected and Converted are final.
- **Cancel** is allowed from Draft or from Confirmed with nothing delivered. An order with delivered quantity must be **Closed**
  (reason required while quantity remains). A Closed or Cancelled order accepts no invoices and is never reopened, even if a linked
  invoice is cancelled later.
- Every transition checks the row version shown on the page (optimistic concurrency).

## Editing

- **Draft**: free edit (header, lines, discounts); lines are matched by id. Quotations are only editable while Draft.
- **Confirmed / PartiallyFulfilled** (`Amend`): quantity can only go **down** and never below the delivered quantity; unit price can
  change only on lines with nothing delivered; the expected date can change; no lines can be added. A reason is mandatory and each
  changed field is logged (`OrderChangeLog`, action `Amend`). Fixed-amount line discounts scale with the quantity, percent discounts stay.
  Reducing every line to its delivered quantity makes the order Fulfilled.

## Conversion

- **Quotation → sales order** (`/Quotations/Convert`, idempotent by request key): only an *Accepted* quotation; copies header, lines,
  prices, discounts and totals (no re-pricing) into a **Draft** sales order dated today (set the delivery date, then confirm);
  the quotation becomes *Converted* and stores the order id.
- **Sales order → invoice / purchase order → receipt**: the order screen links to `/Sales/Create?salesOrderId=…` and
  `/Purchases/Create?purchaseOrderId=…`. The form is prefilled with the party, payment term and the **remaining** quantities, prices and
  discounts (header discount prorated) and shows an ordered / delivered / remaining banner. Lines carry hidden `SalesOrderLineId` /
  `PurchaseOrderLineId`; the user can lower quantities for a partial delivery. The posted line keeps the link.

## Fulfilment rules inside the posting transaction

`SalesService.Create` / `PurchaseService.Create` call `OrderService.ValidateInvoice` inside `PostingService.Atomic` (serializable
transaction + the `FactoryPosting` applock that every posting shares), so **two invoices can never exceed the ordered quantity**:

1. all linked lines must belong to one order of the right kind, of the same party, with matching items;
2. the order must be Confirmed or PartiallyFulfilled;
3. for each order line `already posted + requested ≤ ordered × (1 + tolerance%)` (3 places, rounded down). Otherwise an Arabic message
   states the ordered, delivered and remaining allowed quantity;
4. after saving, `OrderService.Refresh` recomputes the status (Confirmed / PartiallyFulfilled / Fulfilled);
5. `CancellationService.Cancel` saves the cancellation and refreshes the order, so the open quantity is restored automatically.

The tolerance (default 0) is edited at `/SalesOrders/Settings` and applies to sales and purchase orders. A Fulfilled order is closed to
new invoices even if tolerance would allow more. Stock validation, FIFO / allocation, credit limit, period guard and the commercial
rules still run at posting time exactly as for a free invoice.

Replays: invoice requests with the same key return the same document and are not counted twice. The order link is part of the request
fingerprint, while lines **without** a link serialize exactly as before (`JsonIgnore(WhenWritingNull)`), so old request keys keep replaying
byte-for-byte (tested against the legacy shape).

## Screens (Finance policy = Admin/Owner; Employee has no access)

- `/Quotations`, `/SalesOrders`, `/PurchaseOrders`: lists with status chips and filters (status, date range, search, open / late /
  expiring), pagination, progress bar per order; create/edit (Draft only), details with fulfilment progress, linked invoices with their
  status, action buttons, amend form, change log and a print layout (sidebar and buttons hidden; the final PDF design is TASK-058).
- Sales order details show, per line, **committed vs available KG**: the remaining quantity on all open sales orders of the item next to
  the stock available now (read-only indicator, no reservation).
- `/SalesOrders/Shortfall` — **العجز عن تلبية الأوامر**: per item (orders, committed, available, shortage) and per order line, covering
  stock in expected-date order so the earliest promised orders are served first.
- Dashboard card (Admin/Owner): open sales orders and remaining KG, late deliveries (`ExpectedDate` before today), open purchase
  orders, quotations expiring within 7 days; links open the filtered lists. Cards for the screens and the report are on `/More`.
- Sale and purchase details show the order they fulfil.

## Tests (`Tests/Orders/OrderTests.cs`, run with `dotnet run -- --self-test-orders` or the full `--self-test`)

118 checks: Employee blocked on all four controllers; fingerprints unchanged for lines without a link; quotation totals (TASK-054
rules) and price-list source; replay idempotency and payload mismatch; status guards for every kind; auto-expiry on read; conversion
(copy, lock, replay, no second conversion); no stock / ledger / cash / GL effect from any order document; partial and multiple
fulfilments; over-quantity rejection (Arabic); tolerance 5%; party / item / kind / status guards on links; invoice cancellation
restores quantity and status (also for purchase receipts) while a Closed order stays Closed; Close / Cancel rules; amend rules and
audit; stock validated at posting with a failed posting changing nothing; prefill; committed vs available, shortfall and dashboard
numbers; database constraints; **two concurrent invoices (and three) against one order line** (only the allowed ones post); populated
database upgrade, seeded settings and refused downgrade.

## Notes for operators

- Discount limits (TASK-054) are applied when the order is saved; the customer credit limit and overdue rule are checked only when the invoice posts (orders carry no credit exposure).
- Order and quotation numbers use the same `DocumentNumbers` sequence as the other documents.
- Deleting is never offered; use Cancel / Close / Reject so the trail stays.
