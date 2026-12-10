# TASK-053 — Stock take, manual inventory adjustments, minimum stock and reorder alerts

Implemented 8 December 2026 (Africa/Cairo). Builds on TASK-051 (journal) and TASK-052 (period guard).

## Scope

### A. Stock count (`جرد المخزون`, `/StockCounts`, Admin/Owner)
- `StockCount` (`Models/Inventory/StockCount.cs`): `Number` (`CNT-yyyy-000000` from `posting.Number`), `RequestKey`, `Date`,
  `Status` (Draft = 1, Posted = 2, Cancelled = 3), `Notes`, optional scope (`ItemId`, `Stage`), `DocumentId` (the posted
  `MaterialDocument`), `PostedAt` (UTC), `CancellationReason`.
- `StockCountLine`: `BatchId`, `SystemKg` (snapshot), `SnapshotUnitCost` (6 places), `SnapshotMovementId` (highest
  `InventoryMovement.Id` of the batch at snapshot time), `CountedKg` (null until entered), `DifferenceKg` (**persisted computed column**
  `CountedKg − SystemKg`), `Reason`, `PostedCost` (signed cost booked at posting).
- Create: every batch with `AvailableKg > 0` dated on/before the count date, optionally filtered by item and/or stage. Idempotent by
  `RequestKey` (replay returns the same draft).
- Counting screen (`/StockCounts/Details/{id}`): mobile-first cards, large numeric inputs (`inputmode=decimal`), search by item /
  code / batch, 50 lines per page, sticky "حفظ كمسودة" bar. Saving changes only the submitted lines (progress is kept as Draft).
- Post (`PostStockCountViewModel`, own `RequestKey`, `PostingService.Idempotent`, serializable + `sp_getapplock`):
  1. Draft only; date not in the future; `PeriodGuard.Require(date)`.
  2. Every line counted (enter 0 for a missing batch).
  3. **Recount rule**: rejected (Arabic message naming the batches) if any line's batch has a movement with
     `Id > SnapshotMovementId` in the movement ledger — even when the balance came back to the same KG — or its cached balance
     differs from the snapshot. "إعادة العد للسطور المتغيرة" (`Recount`) refreshes only the stale lines' snapshot and clears their count.
  4. Reason required for every non-zero difference.
  5. One `MaterialDocument` (`Kind = StockCount`, same number) is created; each non-zero difference becomes one `InventoryTransaction`.
  6. One journal entry (`JournalSourceType.InventoryAdjustment = 19`) when accounting is active.
- Cancel (Admin/Owner, reason): only Posted counts, only while **no later movement** exists on any affected batch (ledger comparison);
  explicit reversing movements (`IsReversal`) on the same document; document and count become Cancelled; originals retained;
  journal entry reversed; `PeriodGuard.RequireOriginal` + today's period checked. Draft counts are not cancelled (they post nothing).

### B. Manual adjustments (`تسويات المخزون`, `/InventoryAdjustments`, Admin/Owner)
- `InventoryAdjustment`: `Number` (`ADJ-…`), `RequestKey`, `Date`, `BatchId`, `Kg` (signed: + found, − loss), `Cost` (signed, 6 places),
  `Reason` (`AdjustmentReason`: Loss, Theft, Damage, Evaporation (تبخر/رطوبة), MeasurementError, Found, Other), mandatory
  `ReasonText`, `Status` (Finalized / Cancelled), `DocumentId` (`MaterialDocument`, `Kind = InventoryAdjustment`), `CancellationReason`.
- Loss-type reasons (Loss, Theft, Damage, Evaporation) require negative KG; Found requires positive KG.
- Idempotent by `RequestKey` (same payload → same adjustment; changed payload → rejected). Cancellation like counts.

### Costing (shared, `InventoryService.Adjust / Gain / ReverseMovements`)
- Negative difference = `InventoryService.Consume`: proportional `RemainingCost` rounded toward zero at 6 places; the consumption that
  empties the batch takes the residual (same rule as sales/operations). Never allows negative stock.
- Positive difference = `Gain`: KG added at the batch's current unit cost (`RemainingCost / AvailableKg`; for an empty batch
  `OriginalCost / OriginalKg`). No revaluation.
- A gain may not raise `AvailableKg` above `OriginalKg` (existing `CK_Batch_Quantity`, relied on by lineage weights and the
  profitability evidence). Excess found material is recorded as opening stock or a receipt (Arabic message says so).

### GL (TASK-051 `JournalPostingService`)
- Loss: Dr `InventoryLossAccountId` (خسائر فروق الجرد) / Cr Inventory, at batch cost. Gain: Dr Inventory / Cr `InventoryGainAccountId`
  (أرباح فروق الجرد). A count with both posts both pairs in one entry. Cancellation posts the linked reversal entry.
- Before activation nothing is journaled (the opening entry takes `SUM(RemainingCost)`); after activation back-dated adjustments are
  rejected like every other operation. The integrity page keeps GL inventory = `SUM(RemainingCost)` (tested).
- Journal source links and movement links open `/InventoryAdjustments/Document/{documentId}`, which redirects to the owning count or
  adjustment.

### C. Minimum stock and reorder alerts
- `ItemStockLevel` (one row per item, unique `ItemId`): `MinStockKg`, `ReorderKg` (nullable, decimal(18,3)); validated
  `0 ≤ MinStockKg ≤ ReorderKg`, reorder requires a minimum (service + DB check constraint).
  **Deviation**: stored beside `Item` instead of as `Items` columns, because existing upgrade tests (and any legacy-schema tooling)
  insert `Item` rows through the current model into older schemas; new `Items` columns would break them. Functionally identical.
- Editable on the item form (`/Items/Edit`) and in bulk at `/StockAlerts/Thresholds` (50 items per page, row-version checked, all-or-nothing).
- Stock for alerts = total `AvailableKg` of the item across all its batches (single location). An item is **low when stock ≤ MinStockKg**
  (exactly-at-minimum alerts). Archived items never alert.
- `/StockAlerts` ("نواقص المخزون", every signed-in user): filters (search, stage, category), suggested purchase =
  `max(0, (ReorderKg ?? MinStockKg) − current)`; last purchase unit price, supplier and date from finalized purchase documents —
  **loaded only for Admin/Owner**. Navigation entry with a red count badge (all roles); dashboard card (Admin/Owner).

### Reports (Admin/Owner, print-friendly)
- `/InventoryAdjustments/Shrinkage` — finalized adjustments by reason for a period (count, KG, value at cost), plus a line for posted
  count differences; detail list paginated by 50.
- `/StockCounts/Variance` — posted count lines with a difference: system/counted/difference KG and posted value; totals; item filter.

## Rules kept
- Every stock/ledger write goes through `PostingService.Idempotent` / `Atomic`; numbers from `posting.Number`; no own transactions.
- Posted counts/adjustments are never edited or deleted; cancellation = reversing movements + reason.
- Employee: may read `/StockAlerts` quantities only; never prices, suppliers or costs; all count/adjustment screens and reports are
  `[Authorize(Policy = "Finance")]`.

## Migration
`20261208193600_StockCountsAdjustmentsAndReorderAlerts`
- New tables `StockCount`, `StockCountLine`, `InventoryAdjustment`, `ItemStockLevel` (restricted FKs, unique numbers / request keys /
  document ids, check constraints on status, reasons, thresholds, counted KG).
- `CK_JournalEntry_SourceType` widened to `BETWEEN 1 AND 19`. `DocumentKind` gains `StockCount = 5`, `InventoryAdjustment = 6`
  (int column, no schema change). No existing table gains columns; existing data is untouched.
- **Downgrade refuses** (THROW 51053) while any count, adjustment, threshold, kind 5/6 document or source-19 journal entry exists;
  otherwise it drops the new tables and restores the old constraint.

## Deployment
```powershell
dotnet build
dotnet ef database update
```
Back up the database first. No configuration changes. The chart of accounts already contains the inventory loss/gain accounts
(TASK-051); check their mapping at `/Accounting/Settings` if they were changed.

## Tests
`Tests/Inventory/StockControlTests.cs` (121 checks, registered in `FactoryFlowTests.Run`, three disposable databases; full run 1,854 checks passing):
gain / loss / zero differences and computed difference; scope filters; uncounted lines and missing reasons rejected; posting replay and
key reuse; recount required after movement (including a movement that leaves the balance unchanged) and `Recount`; partial and final
consumption cost (6-place rounding, residual), gain on an empty batch; no negative stock and gain above original rejected; adjustment
reason/sign validation, replay idempotency; cancellation rules (later movement rejects, twice rejects, reasons, reversal keeps
originals); shrinkage and variance reports; thresholds (min ≤ reorder, decimals, grid row-version conflict), exactly-at-minimum alert,
suggestion, last price/supplier only for finance, filters, archived items; cached `AvailableKg` / `RemainingCost` reconciled with the
movement ledger after every phase; GL entries for loss/gain/count, back-dated rejection, reversal on cancellation and GL inventory =
`SUM(RemainingCost)` with all integrity checks at zero; populated-database upgrade, allowed empty downgrade, refused downgrade.

```powershell
dotnet build
dotnet run --no-build -- --self-test
```

## Manual checks
1. `/StockCounts/Create` → whole stock → enter counts on a phone-sized window; save; search by item; leave one line empty → posting is refused.
2. Enter a difference without reason → refused; add reasons → post; open a batch (`/Inventory/Details/{id}`) to see the "جرد المخزون" movement.
3. Create a second count, then record a sale from one of its batches → posting refused naming the batch → "إعادة العد للسطور المتغيرة" → recount → post.
4. Cancel the latest count → balances restored, both movements visible; try cancelling an older count with later movements → refused.
5. `/InventoryAdjustments/Create` → loss with reason Theft and positive KG → refused; negative KG → posted; replay (double click) creates one.
6. With accounting active: `/Accounting/Integrity` shows inventory difference 0; the journal shows "جرد / تسوية مخزون".
7. `/Items/Edit` → set min 100 / reorder 300; min 300 / reorder 100 → refused. `/StockAlerts/Thresholds` bulk edit.
8. `/StockAlerts` as Owner (price + supplier columns) and as Employee (no price/supplier); sidebar badge count; dashboard card.
9. Print `/InventoryAdjustments/Shrinkage` and `/StockCounts/Variance` (filters and buttons hidden).

## Known limitations
- Single stock location; per-location thresholds and counts are out of scope.
- A gain cannot exceed the batch's original KG (see Costing); excess is recorded as opening stock / receipt.
- Draft counts cannot be deleted (they hold no stock effect); leave them as drafts or post them.
- Count lines include only batches with stock at creation; a batch emptied earlier cannot receive a "found" difference through a count
  (use a manual adjustment).
- Cancellation is blocked by any later movement on an affected batch, even one that nets to zero; post an opposite adjustment instead.
- Suggested purchase quantity does not consider pending purchases (there are no purchase orders).
- The navigation badge runs one aggregate query per page view.
