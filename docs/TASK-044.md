# TASK-044 — Opening inventory with historical cost

Implemented and verified **8 October 2026, Africa/Cairo**. Scope ends at TASK-044. TASK-045–TASK-049 remain planned.

## Usable workflow

Admin and Owner open **Inventory → + رصيد افتتاحي** (`/Inventory/Opening`). The Arabic RTL form records the material, matching processing stage, KG, total known historical cost, effective opening date and optional reference/notes. It previews unit cost; authoritative calculations and validation run server-side. Dates are entered explicitly and preserved independently of execution timestamps.

Stage is a property of the existing catalog item. Each batch keeps that item's stage; this workflow never changes it. For the same material at another stage, use a separate catalog item with that stage (the same material name is allowed with a distinct code). Multiple entries for one item create separate batches with separate historical costs. All catalog stages, including sellable waste and other, are supported. The supplied historical total is accepted without reconstructing old suppliers, overhead or waste valuation.

Posting creates a finalized `OpeningBalance` material document (`OPN-...`), one line, an identifiable opening batch (`OBL-...`), exactly one positive stock movement and a self-root `BatchOrigin`. This is internal material-document storage, **not a purchase invoice**. No party, supplier payable, payment or expense is created. Existing purchase totals, purchase lists and weighted purchase-price reports filter by Purchase and exclude openings. Batch, workbench and sale tracing label the source as رصيد افتتاحي, with no invented supplier.

The original historical total is authoritative. Unit cost is derived from total / KG, with a six-decimal stored display value. Stock consumption uses existing proportional remaining-cost logic, and final consumption takes the exact residual. For 2,000 KG / 18,000 EGP, the unit cost is 9 EGP/KG; selling 1,000 KG consumes 9,000 EGP and leaves 9,000 EGP on the opening batch.

## Safety and corrections

- `PostingService.Idempotent` provides a persisted request key/payload fingerprint inside the existing serializable transaction and SQL application lock. Same-key replay returns the existing opening document; changed payloads are rejected. Equivalent numeric precision is normalized for fingerprinting. Concurrent retries create one receipt.
- Service validation rejects missing/inactive items, mismatched/undefined stages, missing date/key, nonpositive or precision-invalid KG, negative or precision-invalid cost, out-of-range values and notes over 2,000 characters. A deliberately supplied known zero historical cost is accepted; a missing HTTP cost field is rejected, never inferred as zero.
- Finance authorization protects GET/POST entry, financial opening details and reversal. Global antiforgery protection applies. Employee inventory remains read-only and hides costs and the opening-entry action.
- Posted openings have no edit/delete action. Opening details provide reason-required **Reverse Opening** using the existing cancellation mechanism. An unused opening is marked cancelled and receives an exact opposite stock movement; original date, quantity, cost, notes, identifiers and origin remain intact, with execution audit and reversal reason.
- Any downstream stock movement history blocks reversal, including movements later reversed. This deliberately reuses the existing conservative guard. A used opening must not be silently rewritten; consumed-stock adjustment accounting is future scope. For an unused mistake, reverse it and enter a separate correct opening.
- Check paper schedules against existing system stock before posting. Request replay protection prevents the same submission being repeated; it cannot identify the same physical stock entered intentionally under a new key. Multiple distinct opening batches are allowed, so there is no automatic factory-wide duplicate-stock inference.

Opening batches use the existing sorting and production flow, including crushing and granulation, and FIFO/manual sales. This task does not change the current production allocation algorithm or resolve general overhead, sellable waste valuation or mixed-output attribution policies.

## Database and deployment

**No migration added or required.** `DocumentKind.OpeningBalance` is appended as integer value 4, preserving Purchase=0, Sale=1, Sorting=2 and Production=3. Existing document/line/batch/movement/origin tables already support the data and nullable PartyId. No entity fields or EF configuration changed. `dotnet ef migrations has-pending-model-changes --no-build` reported: “No changes have been made to the model since the last migration.”

Deploy the updated application against the existing project's established migration baseline; TASK-044 adds no database-update step. Verification did not seed, migrate or write the application database. Existing older binaries assume all root sources are purchases with suppliers; reverting to such a binary after opening entries exist can break document links or source rendering. Keep an opening-aware binary available for operational rollback and preserve posted records. Historical as-of valuation/period closing and independently effective-dated stock reversals are outside TASK-044.

## Automated verification

| Command | Observed result |
| --- | --- |
| `dotnet build --nologo` | Success, 0 warnings, 0 errors; Razor views compiled. |
| `./scripts/test.ps1` | Success, **465 checks passed** using the actual in-project SQL integration runner, including the new opening tests and existing regression suites. GUID-named test database removed. |
| `python scripts/verify-opening-http.py` | Success, **31 HTTP checks passed**, using the real MVC application, authentication, model binding, antiforgery and Razor rendering. A separate GUID-named LocalDB database was seeded for verification, then removed; server stopped. |
| `dotnet ef migrations has-pending-model-changes --no-build` | No model changes since the last migration. |

`Tests/Integration/OpeningInventoryTests.cs` covers the 2,000 KG / 18,000 EGP example, one receipt, no purchase/ledger/payment/expense/supplier side effects, separate historical costs/stages, validation and no partial effects, concurrent/repeated requests, original dates, opening roots propagated through sorting/crushing/granulation, FIFO/manual sales over months, supplier-free sale tracing, proportional cost and final residual, zero known cost, reversible unused stock, blocked used stock, retained correction evidence, purchase metrics/price isolation and cost-ledger reconciliation. It also checks controller policy metadata, invalid model behavior and wrong-kind/missing routes. The existing runner finishes with quantity-ledger reconciliation.

The HTTP script additionally exercises real Admin/Owner/Employee/anonymous behavior, required cost binding, invalid stage preserving the form/request key, CSRF rejection, submission/replay, inventory and workbench navigation, sale rendering and exact cost consumption, reversal error display, successful unused reversal and cost privacy. Requires Python 3, `sqlcmd`, SQL Server LocalDB and the built Debug/net10.0 application on Windows. Run it from any directory; it locates the project from the script path. It never targets the configured application database. This is HTTP/render verification, not a pixel-level browser or JavaScript interaction test.

## Changed files

| Files | Change |
| --- | --- |
| `Services/OpeningInventoryService.cs` (new) | Dedicated atomic opening command and root provenance. |
| `ViewModels/Inventory/CreateOpeningInventoryViewModel.cs` (new) | Explicit bound opening input with field validation. |
| `Controllers/InventoryController.cs` | Finance-only entry/detail/reversal endpoints, choices and validation feedback. |
| `Views/Inventory/Opening.cshtml`, `Views/Inventory/OpeningDetails.cshtml` (new) | Complete Arabic entry/detail/correction workflow. |
| `wwwroot/js/opening-inventory.js` (new) | Derived unit-cost preview. |
| `Views/Inventory/Index.cshtml`, `Views/Inventory/Details.cshtml` | Entry link, opening kind and source labels/links. |
| `Models/Common/Enums/DocumentKind.cs`, `Models/Documents/MaterialDocument.cs` | Append opening kind; update normalized-document comment. |
| `Services/InventoryService.cs` | Optional receipt batch prefix; existing callers retain LOT. |
| `Program.cs` | Register opening service. |
| `Helpers/Labels.cs`, `Helpers/DocumentLinks.cs` | Opening Arabic label and dedicated source-document route. |
| `Services/SalesTraceabilityService.cs`, `ViewModels/Sales/SaleSourceViewModel.cs` | Preserve source kind; handle supplier-free origins safely. |
| `Views/Operations/Index.cshtml`, `Views/Sales/_SaleSources.cshtml` | Opening-aware source displays. |
| `Tests/Integration/OpeningInventoryTests.cs` (new), `Tests/Integration/FactoryFlowTests.cs` | New checks integrated into the existing runner. |
| `scripts/verify-opening-http.py` (new) | Repeatable real MVC/SQL verification on disposable LocalDB. |
| `README.md`, `IMPLEMENTATION.md`, `PROJECT_AUDIT.md`, `docs/TASK-044.md` (new) | Usage, task status, dated audit addendum and implementation evidence. |

## Manual verification steps

Use a development/test database and an Admin or Owner account:

1. Open Inventory → رصيد افتتاحي. Choose/create the شكاير catalog item at the desired stage. Enter 2026-10-01, 2,000 KG, 18,000 EGP and a paper-record reference. Confirm the preview is 9 EGP/KG and save.
2. Verify the opening details and linked OBL batch show the original date, stage, 2,000 KG and 18,000 EGP. Inspect movements: one +2,000 KG / +18,000 EGP receipt. Inspect the source: Opening Balance, no supplier.
3. Compare October purchase totals and supplier accounts before/after; neither changes. Submit the same request again (browser retry/back submission); confirm the same document and batch rather than a second receipt.
4. Add another opening batch for the same material with another historical cost. Verify both costs remain separate. For another processing stage, choose a catalog item with that stage; a mismatched stage must fail.
5. Process part of a suitable opening batch through sorting/production, then inspect carried cost and origin. Sell part directly or after processing using the intended manual batch allocation (FIFO chooses the oldest eligible date). Verify sale cost equals the batch's carried cost for the sold KG and source display says Opening Balance. Repeat in another month; inspect the remaining cost.
6. Try reversing an opening used by production or sales; verify a clear rejection and unchanged stock. Create an unused test opening, reverse it with a reason, and verify zero available balance plus retained original and reversal movements. Enter the corrected stock as a separate opening.
7. Test zero/negative KG, negative cost and omitted cost; verify rejection. Log in as Employee: inventory should remain accessible without cost columns or the opening action; direct entry/detail/reversal URLs must deny access.

STOP: no expense-classification, overhead allocation, COGS reporting, profitability reporting or broader TASK-049 implementation is included.
