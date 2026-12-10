# TASK-054 — Commercial terms: discounts, payment terms, credit limits and price lists

Implemented 8 December 2026 (Africa/Cairo). Builds on TASK-051 (journal), TASK-052 (period guard) and TASK-053.

## Scope

### 1. Discounts (sales and purchases)
- Per line: `DiscountPercent` **or** `DiscountAmount` (both together are rejected). Per document: `DocumentDiscountAmount`.
- Stored beside the existing tables (see *Design decision*):
  - `DocumentLineCommercial` (one row per new sale/purchase line): `GrossTotal`, `DiscountPercent` (null for a fixed amount),
    `DiscountAmount` (the resulting line discount), `DocumentDiscountShare`, `PriceSource`, `PriceListItemId`, `ListUnitPrice`.
  - `DocumentCommercialTerms` (one row per new sale/purchase): `GrossTotal`, `LineDiscountTotal`, `DocumentDiscountAmount`,
    `DiscountTotal`, `PaymentTermId`, `DaysNet`, `DueDate`, `CreditOverrideReason`, `CreditOverrideBy`.
- `MaterialDocumentLine.UnitPrice` stays the entered price; `MaterialDocumentLine.Total` and `MaterialDocument.Total` are **NET**
  ("net payable" semantics unchanged). Ledger entry, payment remaining, aging and credit use the net total.
- Calculation (`CommercialService.Calculate`, server-side only):
  1. Line gross = `Rules.Money(qty × price)` (2 places, away from zero).
  2. Percent discount = `Rules.Money(gross × % / 100)`; fixed discount must have ≤ 2 places and be ≤ gross.
  3. Header discount ≤ sum of (gross − line discount). Distributed proportionally to (gross − line discount): each share is
     truncated to piastres, then the remaining piastres go one by one to the largest remainders (ties → earlier line), never
     above a line's value. Shares always sum exactly to the header discount; no line becomes negative.
  4. Line net = gross − line discount − share. Document net = Σ line net.
- Limits: `CommercialSettings` (single row, seeded 100 % / 100 %): `MaxLineDiscountPercent` (line discount ÷ line gross) and
  `MaxDocumentDiscountPercent` ((line discounts + header discount) ÷ document gross). Exceeding either is rejected in Arabic.
- Purchases: the batch is received at the **net** line value (`InventoryService.Receive(d, line, line.Total)`), so valuation and
  later COGS use net cost. Sales: revenue is net; COGS comes from the saved allocation costs and is unaffected.
- Reports: profitability "Material/Customer/…" sections show `إيراد قبل الخصم` and `خصم مبيعات` beside the net `إيراد البيع`
  (not in source-batch sections, where discounts are not attributed to sources). Invoice details show gross / discount / net,
  the per-line discounts and price source.
- GL (TASK-051, `JournalPostingService.DocumentLines`): **gross method for sales** — Dr Receivables (net), Dr Sales discounts
  (`SalesDiscountsAccountId`, existing account), Cr Sales revenue (gross); purchases post at net cost (Dr Inventory = net batch
  cost, Cr Payables net), so no purchase-discount account is used. Reversal on cancellation rebuilds the same lines.
  Receivables/Payables/Inventory reconciliation checks stay at zero (tested with accounting activated).

### 2. Payment terms
- `PaymentTerm` (`Name`, `DaysNet` 0 = cash, `IsActive`); seeded: نقدي (0), 7 أيام, 15 يوم, 30 يوم, 60 يوم. Managed at `/CommercialTerms`
  (deactivate, never delete; one active cash term must remain).
- Party default term: `PartyCommercialTerms.DefaultPaymentTermId` (`/CommercialTerms/Party/{id}`).
- At posting: explicit term → party default → cash. The document snapshots `DaysNet` and `DueDate = Date + DaysNet`; editing the
  term later never changes posted due dates. Shown on sale/purchase details.
- Aging (`AgingService`, `/CommercialTerms/Aging?kind=Customer|Supplier&asOf=`, drill-down `/CommercialTerms/AgingParty/{id}`):
  open = net total − non-cancelled payments explicitly linked to the invoice (dated ≤ as-of). If the party ledger balance is below
  the sum of open invoices, the difference (unlinked payments, payments left on cancelled invoices, corrections) is applied FIFO
  by due date **as an on-screen suggestion only**; the stored ledger is never changed. A ledger balance above the open invoices
  (opening balances, manual corrections) is shown as "غير مرتبط بفاتورة" and not aged. Buckets by days past due:
  غير مستحق (≤ 0), 1-30, 31-60, 61-90, 90+. Cancelled invoices are excluded. Documents posted before TASK-054 age from their date.
- Dashboard card "متأخرات" (Admin/Owner dashboard only): overdue customer balance and overdue supplier balance.

### 3. Credit limits
- `PartyCommercialTerms.CreditLimit` and `MaxOverdueDays` (customers only, nullable = no rule).
- Sale rule (`CommercialService.CreditViolation`, inside the existing `PostingService` serializable transaction + app lock, before the
  sale's own ledger entry): current ledger balance + (net − paid at entry) must not exceed the limit, and no invoice may be overdue
  by more than `MaxOverdueDays` (aging as of the sale date). A violation blocks the sale with an Arabic message unless
  `CreditOverrideReason` is entered by Admin/Owner; the reason and user are stored on `DocumentCommercialTerms` and shown on the
  sale details page. (Sales are already Finance-policy only; the service also checks the role.)
- Customer card (`/Customers/Details/{id}` and the terms page): limit, used (ledger balance), available, overdue amount and oldest
  overdue days.

### 4. Price lists
- `PriceList` (`Name`, `Kind` Sales | Purchase, `IsActive`, `ValidFrom`/`ValidTo` nullable, `IsDefault` — at most one per kind,
  filtered unique index), `PriceListItem` (`ItemId`, `PricePerKg` 6 places, `MinQuantityKg`, `IsActive`). Party list:
  `PartyCommercialTerms.PriceListId` (kind must match the party).
- Tier: among active rows of the list for the item, the highest `MinQuantityKg` not above the line quantity applies.
- Resolution: party list (active, valid on the document date, with a matching tier) → default list of the kind → none.
- Forms: `/PriceLists/Quote` (JSON) prefills an untouched/zero price when customer/supplier, item, quantity or date change; a typed
  price is never overwritten. The server re-resolves at posting: equal to the list price → `PriceSource.List` + list item id,
  otherwise `Manual`; `ListUnitPrice` keeps the list price snapshot either way.
- CRUD + bulk grid at `/PriceLists/Edit/{id}` (row-version checked). Changing a tier deactivates the old row and inserts a new one;
  "حذف" deactivates. Posted lines keep their own price and snapshot: editing a list never changes posted documents.
- Report "فرق السعر عن القائمة" `/PriceLists/Variance` (period, kind, only different): line price vs list snapshot, per kg and value.

### 5. Forms
- Sale and purchase create: payment term select, per-line discount % / amount, header discount, live gross / discount / net preview
  (`workflow.js`), price prefill (`wwwroot/js/commercial.js`), credit override reason (sale). All fields use `asp-for`, so rows and
  values survive a validation round-trip; the quick-create customer/supplier modal is unchanged.

## Design decision — side tables instead of new columns
Existing upgrade tests (and any legacy tooling) insert `Party`, `MaterialDocument` and line rows through the current EF model into
older schemas (same reason as TASK-053's `ItemStockLevel`). New columns on `Parties`, `Documents` or `DocumentLine` would break them.
The commercial data therefore lives in one-to-one tables keyed by unique `PartyId`, `DocumentId` and `DocumentLineId`. A missing row
means "pre-TASK-054": zero discount, gross = total, cash, due on the document date.

## Rules kept
- Every posting still runs in `PostingService.Idempotent` (serializable + `sp_getapplock`). Sales/purchases without any commercial
  field keep their **pre-TASK-054 request fingerprint** (same JSON), so in-flight replays still match; a payload with terms or
  discounts has its own fingerprint (reusing a key with a different discount is rejected).
- Master data (settings, terms, party terms, price lists) is saved through `PostingService.Atomic`.
- No hard delete, FKs restricted, check constraints on all amounts/percentages, decimal precision explicit in
  `Data/Configurations/CommercialConfiguration.cs`.
- All new screens/endpoints are `[Authorize(Policy = "Finance")]` (Admin/Owner). Employee sees no prices, discounts, balances or costs.

## Migration
`20261208194548_CommercialTermsDiscountsCreditPriceLists`
- Up: creates `PaymentTerm`, `PartyCommercialTerms`, `DocumentCommercialTerms`, `DocumentLineCommercial`, `PriceList`, `PriceListItem`,
  `CommercialSettings`; seeds the five payment terms and the settings row. No existing table or row is modified, so every stored
  total, ledger entry and journal entry is unchanged (tested on a populated database).
- Down: allowed while only seeds exist; refused with SQL error **51070** when any document commercial row, party terms row or price
  list exists (that evidence would be lost).

## Deployment
1. Back up the database.
2. `dotnet ef database update` (or deploy the migration bundle).
3. Review `/CommercialTerms` (discount limits default to 100 %), create price lists and party terms as needed.

## Tests
`Tests/Commercial/CommercialTermsTests.cs`, registered in `Tests/Integration/FactoryFlowTests.cs` (83 checks):
discount rounding and distribution (incl. piastre residuals and limits), purchase discount → batch cost and supplier ledger,
sale net totals in ledger and profitability (gross/discount shown), price source List/Manual and snapshot, list edits not touching
posted lines, variance report, due dates (explicit / party default / cash), aging buckets and boundaries with partial and unlinked
payments, supplier aging, credit limit block/allow/override (stored), MaxOverdueDays block/boundary, tier selection and validity
fallback, legacy fingerprint and key reuse, settings limits at posting, cancellation in ledger and aging, GL gross method with
reconciliation at zero (activated accounting) and after cancellation, populated-database upgrade, downgrade allowed/refused,
Finance-only controllers.

Commands:
```
dotnet build
dotnet run --no-build -- --self-test
```
Result: **1,937 checks passed** (1,854 before + 83).

## Manual checks
1. `/PriceLists` → new sales list, default, PET 25/kg from 0 kg (and a 100 kg tier) → save.
2. `/Sales/Create`: choose customer and PET, quantity 10 → price 25 "من القائمة"; 10 % line discount + 5 header → preview gross 250,
   discount 30, net 220 → save → details show gross / discount / net, term and due date; ledger and remaining = 220.
3. Type a different price → saved as "سعر يدوي"; it appears in `/PriceLists/Variance`.
4. Customer → "الشروط التجارية": limit 100, term 30 يوم → a 220 unpaid sale is blocked; enter an override reason → saved and shown.
5. `/CommercialTerms/Aging` (customers and suppliers), drill-down, and the dashboard "متأخرات" card.
6. Purchase with a discount → batch cost (inventory screen) equals the net line value.
7. Sign in as Employee: `/CommercialTerms`, `/PriceLists`, `/PriceLists/Quote` are forbidden.

## Known limitations
- Aging's FIFO application of on-account credit is display-only; there is no stored payment-to-invoice allocation.
- Credit "used" is the full ledger balance (including opening balances and unlinked items), not only open invoices.
- Discounts are not attributed to source batches in the source-split profitability sections (net revenue is).
- No purchase/sales returns or settlement (early payment) discounts.
- Price-list currency is EGP per kg only; no per-unit or per-party discount schedules.
- Local note: on this machine the build's precompressed static assets (`obj/…/compressed/*-{0}-*.gz`) are served empty, which stops
  every page script under the dev server; not related to this task (plain/range requests return the files).
