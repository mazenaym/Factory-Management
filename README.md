# Plastic Factory Management

A single ASP.NET Core MVC application for an Arabic-speaking plastic recycling/trading factory. The application includes purchases, sorting, configurable manufacturing stages, batch inventory, sales, party ledgers, workers/payroll, expenses, cheques, saving associations, dashboards, and reports.

## Run locally

Requirements: .NET 10 SDK and SQL Server. The default development connection uses SQL Server LocalDB (`MSSQLLocalDB`).

```powershell
dotnet restore
dotnet tool restore
dotnet ef database update
dotnet run -- --seed
dotnet run --urls http://localhost:5080
```

Open http://localhost:5080. The seed command is allowed only in the Development environment, which the local launch profile selects. It creates this local demonstration login:

- Email: `admin@factory.local`
- Password: `Factory-Dev!2026`

Seeding also creates Arabic sample materials, a supplier, customer, worker, expense categories, crusher/granulator stages, and a complete purchase → sorting → crusher → granulator → sale chain. It does not overwrite an existing catalog. Browser acceptance checks leave additional clearly named demonstration records in the local development database.

## SQL Server and production setup

`appsettings.json` contains the development connection:

```text
Server=(localdb)\MSSQLLocalDB;Database=PlasticFactory;Trusted_Connection=True;MultipleActiveResultSets=False;TrustServerCertificate=True
```

Override `ConnectionStrings__Factory` with the intended SQL Server connection when deploying. Use the appropriate encrypted production connection, an HTTPS endpoint, and `ASPNETCORE_ENVIRONMENT=Production`. Run `dotnet ef database update` against that connection before starting the application. Migrations are checked into `Data/Migrations`; normal web startup does not silently modify the database.

To provision a real user without development seed data, supply `UserEmail`, `UserPassword`, and `UserRole` through environment variables or a secret provider, then run:

```powershell
dotnet run --no-launch-profile -- --create-user
```

Allowed roles are `Admin`, `Owner`, and `Employee`. Remove the temporary password environment variable afterward. This command refuses to overwrite an existing user. Admin/Owner can access finance and posting workflows; Employee has read-only inventory/traceability access without costs or financial screens. Identity handles password hashing, cookies, lockout, and authentication. All MVC mutation forms use antiforgery validation and explicit input models.

## Daily workflow UI

The navigation has seven areas: الرئيسية، الوارد، التشغيل، الصادر، الحسابات، العمال، المزيد. The dashboard defaults to today and offers incoming, batch processing, outgoing, expense and payment actions. Suppliers/customers can be created in an invoice modal without losing invoice rows. Native selections support text filtering. Initial payments and invoice totals remain part of the same posting.

The material workbench carries the selected material into sorting/production and suggests the next configurable stage. Operators choose a material and quantity from its combined stock balance; sorting, production and sales automatically consume eligible inventory sources FIFO. Weight balance, yield, waste and operating costs update before submission. Incoming orders and historical source/cost evidence remain available in expandable audit details. See [material stock implementation and verification](docs/material-stock/IMPLEMENTATION.md).

Workers have one dated attendance roster, with all new rows saved atomically using the existing rules. Already recorded workers are retained, and finalized payroll days are shown as locked. Payroll uses an inclusive start/end date range. Daily pay is weekly wage divided by six; unrecorded dates in the range count as absence, and dates before employment are excluded. Drafts show attendance counts, partial-day equivalents, overtime and advance deductions and refresh when attendance is added or corrected. Existing weekly payrolls retain their original calculation rules.

Associations now have a monthly obligations summary and due-date schedule, followed by independent association cards. Each card shows paid/remaining totals, each round's payment state, the user's payout turn and its month. Full/partial payment uses one modal on the same page. Month totals are based on installment due months, including payments against those installments; a prepayment for a later installment does not reduce the selected month's obligations. Overdue amounts are shown separately and may overlap the selected month. Payout-turn labels do not imply money has been received. Summary totals include all associations regardless of search/pagination.

See `UI-CONSOLIDATION.md` for the old-to-new navigation mapping. No entity or schema changes were required for this UI refactor.

## Project organization

There is exactly one application `.csproj`. No repository, unit-of-work abstraction, CQRS, mediator, or class-library projects are used.

```text
Controllers/                 One controller per business feature
Models/
  Catalog/                   Item, ProductionStage
  Parties/                   Party (customer or supplier)
  Documents/                 MaterialDocument, MaterialDocumentLine
  Inventory/                 InventoryBatch, InventoryTransaction,
                             BatchLineage, BatchOrigin
  Production/                TransformationInput
  Sales/                     SalesBatchAllocation
  Finance/                   PartyPayment, LedgerEntry, Expense,
                             ExpenseCategory, Cheque
  Workers/                   Worker, Attendance, WorkerAdvance,
                             Payroll, PayrollLine, AdvanceDeduction
  Associations/              SavingAssociation, AssociationInstallment,
                             AssociationPayment
  Identity/                  ApplicationUser
  Common/                    AuditedEntity and individual enums
ViewModels/                  Typed inputs/read models grouped by feature
Services/                    One cohesive service per file
Data/Configurations/         Substantial entity configuration
Data/Migrations/             SQL Server migrations and model snapshot
Data/Seed/                   Development data and user provisioning
Views/                       Explicit feature folders and shared display partials
Helpers/                     Arabic labels, business date, document links
Tests/Integration/           SQL-backed end-to-end and concurrency checks
Tests/Payroll/               Payroll calculation and lifecycle checks
wwwroot/                     Local Bootstrap, CSS and form JavaScript
```

The normalized `MaterialDocument`/`MaterialDocumentLine` tables are internal storage for posted material documents. `Party` similarly shares storage for customers and suppliers. Their public workflows are explicit: `PurchasesController → PurchaseService`, `SalesController → SalesService`, `SortingController → SortingService`, and `ProductionController → ProductionService`. The forms do not select an arbitrary document/party type. Supplier and customer inputs have distinct types and controllers. No artificial entity classes were added merely to duplicate storage.

Sorting and production share `MaterialTransformationService` only for the common atomic material-flow calculation. The request to that engine is internal. EF Core is injected directly into services.

## Inventory and traceability

Daily operations use one balance per material ID (including its registered stage). `/Inventory` lists combined quantities and valuation, `/Inventory/Material/{id}` shows consolidated movements, and `/Operations?itemId=...` starts work from the material. Selected-date availability means current remaining stock received on or before that date; it is not a historical closing balance. Incoming records and internal cost layers are preserved without a schema migration or data rewrite.

Admin/Owner can record paper-to-system opening stock from **Inventory → رصيد افتتاحي** (`/Inventory/Opening`). Choose a material and its matching catalog stage, effective date, KG and total known historical cost; the unit cost is derived. Each entry creates an `OPN` opening document, an `OBL` source batch and one stock receipt, without purchases, supplier debts, payments or expenses. Multiple batches keep separate costs. No supplier is fabricated. Opening origins survive sorting, production and sales. An unused opening can be reversed with a reason; any downstream movement history blocks reversal. Posted entries cannot be silently edited. See [TASK-044](docs/TASK-044.md) for verification, deployment and manual checks.

KG is the stock unit. User-entered physical quantities have at most three decimal places. Positive inventory transactions receive stock; negative transactions consume stock. Explicit reversing transactions undo cancelled documents. `InventoryBatch.AvailableKg` and `RemainingCost` are transactional cached balances; integration tests reconcile them against the immutable movement ledger.

Every purchase line creates a source batch. Transformations persist:

1. Actual consumed input KG and cost (`TransformationInput`).
2. New output batches and positive stock transactions.
3. Parent → child proportional output attribution (`BatchLineage`).
4. A flattened, immutable snapshot of original purchase-batch contributions (`BatchOrigin`).
5. Explicit discarded waste quantity and reason on the operation.

For 200 KG from A and 300 KG from B producing 450 KG, the output records 180 KG from A and 270 KG from B. A later transformation propagates these saved proportions. Historical lineage is never reconstructed from current stock. Six-decimal allocations place rounding residuals in the final contribution so totals remain exact. The UI clearly labels this as proportional attribution, not physical measurement.

Batch pages show parents, children, original suppliers/purchases, remaining source shares, movements, and downstream sales. Sale details also show source KG calculated from the saved batch-origin snapshot and the immutable sale allocation, independent of current inventory. Opening a purchase's batches provides forward tracing into later stages and sales.

### Stock counts, adjustments and reorder alerts

Admin/Owner run physical stock takes at `/StockCounts` (`CNT`): a draft snapshots every batch with stock (optionally one item or stage), the mobile counting screen saves progress, and posting turns each non-zero difference (reason required) into a stock movement on one `StockCount` document. Posting is refused when any counted batch moved after its snapshot (checked on the movement ledger), and "إعادة العد" refreshes those lines. Manual adjustments (`/InventoryAdjustments`, `ADJ`) record a loss or a found quantity on one batch with a reason (loss, theft, damage, evaporation/moisture, measurement error, found, other) and a mandatory explanation. Losses consume KG at proportional batch cost (the final consumption takes the residual); gains add KG at the batch's current unit cost, never above the batch's original KG and never to negative stock. Both are idempotent by request key, journaled (inventory loss / gain accounts) once accounting is active, and cancellable only while no later movement touched the batch, by reversing movements. Items carry a minimum stock and reorder quantity (item form or bulk grid at `/StockAlerts/Thresholds`); `/StockAlerts` ("نواقص المخزون") lists items whose total available KG is at or below the minimum with the suggested purchase quantity, plus last purchase price and supplier for Admin/Owner only, with a navigation badge and a dashboard card. Shrinkage and count-variance reports are print-friendly. See [docs/TASK-053.md](docs/TASK-053.md).

## Sorting, production and cost

Inputs must equal all inventory outputs plus explicitly recorded discarded waste. Any measurement difference needs an explicit waste entry and reason. Sellable waste is a normal catalog material with the SellableWaste stage and is included among output lines.

Input material cost plus manufacturing cost (`input KG × cost/KG`) and other direct costs is distributed over sellable output weight, including sellable waste. Discarded waste has zero remaining inventory value. Partial consumption takes proportional remaining cost; final consumption takes the residual. Internal allocated costs use six decimals; invoice money uses two. Manufacturing costs remain attached to the operation and are reported separately from generic expenses.

Sorting/production details now show a historical cost reconciliation from saved consumed input costs plus the operation's newly added direct cost to original output-batch costs. Enter only new eligible costs for the current operation; earlier stage costs already travel with the input batch. For new operations, the rounded document total is distributed to line displays with a deterministic final-output cent residual; six-decimal stock valuation is unchanged. Old line rounding differences are displayed without rewriting history. Proportional output ancestry is explicitly labelled estimated, not physically verified. General overhead and automatic Expense-record capitalization remain unimplemented pending approved eligibility/allocation rules; sellable-waste valuation is unchanged. See [TASK-046](docs/TASK-046.md) for SQL/HTTP verification and blockers.

Yield is good output KG ÷ input KG × 100; sellable waste is excluded from good output. Production stages are configurable; the seed supplies crusher and granulator. The application requires at least one positive sellable output for a transformation. Item stages cannot be changed after transactions exist; archive the material and create another instead, preserving historical yield/waste classification.

## Sales, payments and ledgers

Sales select material, quantity and price. The shared inventory service allocates consumption automatically FIFO by receipt date then ID, as it does for sorting and production. Web forms cannot bind manual source allocations. Internal allocation records retain exact historical costs and traceability. Prices, totals and balances are calculated server-side.

Positive party-ledger amounts increase what the customer owes the factory or what the factory owes the supplier. Negative amounts represent collections/payments. Opening balances are ledger entries, not editable debt fields. Payments can be linked to an invoice or recorded on account. Overpayments appear as account credits. A document's displayed remaining amount considers only payments explicitly linked to it; the party ledger is authoritative for the full account balance.

Pending cheques do not affect debt. Only cashing creates the linked payment and ledger entry, inside the same transaction, once. Pending cheques may instead be returned or cancelled. A cashed cheque cannot be changed through the pending-cheque action.

Purchases, sales and transformations post as finalized records. There is no hard-delete action for them. Cancellation adds stock/ledger reversals, retains all original records, and refuses cancellation when an output batch has any subsequent movement. Linked payments are retained as account credits until explicitly cancelled; cheque settlements are not casually reversible. Reports exclude cancelled invoices/operations while movement and party-ledger history retain the reversals.

### Commercial terms: discounts, payment terms, credit limits and price lists

Sale and purchase lines accept a discount as a percent **or** a fixed amount, and the invoice accepts a header discount; everything is calculated on the server (money at 2 places, away from zero). The header discount is spread over the lines in proportion to their value after the line discount (largest-remainder piastres, never below zero). `MaterialDocument.Total` and every line `Total` are **net**: the party ledger, payments, remaining amounts and aging use the net value; purchase batches are received at the net line value, so inventory valuation and later COGS use net cost; sale discounts reduce revenue and never COGS. Gross, discount and net are stored in `DocumentCommercialTerms` / `DocumentLineCommercial` and shown on the invoice. Limits per line and per document live in the single `CommercialSettings` row (`/CommercialTerms`). In the general ledger sales use the gross method (Cr Sales revenue gross, Dr Sales discounts, Dr Receivables net); purchases post at net cost.

Payment terms (`نقدي، 7 أيام، 15 يوم، 30 يوم، 60 يوم`, editable) give each posted sale/purchase a term and `DueDate = Date + DaysNet`, defaulting to the party's term and then cash. `/CommercialTerms/Aging` buckets unpaid invoice balances (current, 1-30, 31-60, 61-90, 90+ days overdue) for customers or suppliers with a per-party drill-down; unlinked credits are applied FIFO on screen only. The dashboard shows a "متأخرات" card. Customers may carry a credit limit and a maximum overdue age: a sale whose unpaid part would exceed the limit, or a customer with an invoice overdue longer than allowed, is blocked inside the posting transaction unless Admin/Owner types an override reason, stored on the invoice with the user. Price lists (`/PriceLists`, sales or purchase, validity dates, one default per kind, quantity tiers) prefill the form price from the party's list then the default list; each line records `PriceSource` (List / Manual) and a list-price snapshot, so editing a list never changes posted documents. `/PriceLists/Variance` reports price differences vs the list. All of it is Admin/Owner only. See [docs/TASK-054.md](docs/TASK-054.md).

### Sales and purchase returns

Returns are real documents next to cancellation (which stays the tool for mistakes). "إنشاء مرتجع" on a finalized sale or purchase opens a prefilled form with the original, already-returned and maximum KG per line; a return may be partial and repeated, never above the original minus what finalized returns already took, dated on or after the original. Sales returns (`/SalesReturns`, `SRT`) credit the customer at the original **net** price (discount share included; the last return of a line takes the residual). Good goods go back into the original batches at the saved sale allocation costs, last allocation first (LIFO, mirroring the FIFO sale); damaged goods add no stock and their saved cost becomes a loss. Purchase returns (`/PurchaseReturns`, `PRT`) debit the supplier and take goods out of the purchase batch at its cost, only up to the batch's available KG — the message names the batch and where its stock moved. An optional cash/bank refund is allowed up to the party's credit balance after the return. Returns are idempotent by request key, journaled (sales returns / AR, inventory / COGS, inventory loss / COGS for damaged goods; AP / inventory with a purchase-returns difference), shown on the original document, party statement, profitability and sales reports (sales, returns, net) and in a returns report by period, party, item and reason. Cancelling a return needs a reason and is allowed only while the restored stock has not moved; it posts reversing records. A document with a live return cannot be cancelled. Admin/Owner only. See [docs/TASK-055.md](docs/TASK-055.md).

### Quotations, sales orders, purchase orders and partial fulfilment

Pre-invoice documents (`/Quotations` QTN, `/SalesOrders` SO, `/PurchaseOrders` PO; Admin/Owner only) that **never touch stock, ledger, cash, payments or the GL** and do not reserve stock; only the posted invoice / receipt does. Status machines are enforced server-side: quotation Draft → Sent → Accepted / Rejected / Expired (a Sent quotation past its validity date expires automatically when read) → Converted; orders Draft → Confirmed → PartiallyFulfilled → Fulfilled, or Cancelled (only before anything is delivered) / Closed (reason required while quantity remains). Draft documents edit freely; a confirmed order can only lower quantities (never below the delivered KG) and change prices on undelivered lines, always with a reason recorded in the order change log. An Accepted quotation converts (idempotently) into a Draft sales order with the same lines, prices and discounts; an open order opens the normal sale / purchase form prefilled with the remaining quantities and keeps `SalesOrderLineId` / `PurchaseOrderLineId` on the posted lines. Delivered quantity is derived from the non-cancelled posted lines and checked inside the same serialized posting transaction, so concurrent invoices can never exceed the order plus the configurable over-delivery tolerance (`/SalesOrders/Settings`, default 0); cancelling an invoice or receipt returns its quantity to the order. Order screens show ordered / delivered / remaining with a progress bar, linked invoices, committed vs available KG, and a print layout; the report "العجز عن تلبية الأوامر" (`/SalesOrders/Shortfall`) compares open sales orders with stock, and the dashboard shows open sales orders, late deliveries, open purchase orders and expiring quotations. See [docs/TASK-056.md](docs/TASK-056.md).

## Treasury and bank reconciliation

Cash and bank accounts (`/Treasury`, Finance only) hold real balances. Every customer receipt, supplier payment, cashed cheque, paid expense, worker advance and paid payroll posts exactly one signed `CashTransaction` (positive in, negative out) in the same transaction; pending/returned/cancelled cheques move nothing. Forms let you pick the account (filtered by method) or fall back to the default cash/bank account. Cancellations add linked reversal movements; originals stay. `CashAccount.CurrentBalance` is a cached sum of movements, updated only under the posting lock; outgoing movements are rejected when they would overdraw an account that does not allow a negative balance. Transfers (`TRN-…`) post both legs atomically and are cancelled by reversal. Statements show opening, running and closing balances with links to the source document; a daily summary and a dashboard card show today's flows and balances. Enter real opening balances on `/Treasury/Opening` after upgrading — the migration creates `الخزنة الرئيسية` and `البنك الرئيسي` (overdraft allowed) and backfills history without inventing an opening balance.

**Payment types (TASK-059).** Accounts can be Cash, Bank, Vodafone Cash or InstaPay; each payment method maps to one account type (Cash→Cash, BankTransfer→Bank, VodafoneCash→VodafoneCash, InstaPay→InstaPay, Other→any, Cheque→cheque module, cashed into Bank/Cash), enforced in the forms and on the server. Accounts keep a provider and a masked reference only, optional informational daily/monthly limits, and an optional fee (percent + fixed) applied by ticking «تطبيق رسوم الخدمة», which posts a separate linked `Fee` movement (and bank-fees GL entry) that is reversed with its parent. `/Treasury/Movements` lists every movement with filters, all-row totals, print and Excel export; `/Treasury/Cheques` is the cheque portfolio (informational totals, never part of balances). A coverage audit and tests fail if any money event lacks exactly one movement. **Exception:** association installment payments stay informational and create no cash movement. Downgrading the migration is refused once new-type accounts or fees exist. See [docs/TASK-059.md](docs/TASK-059.md).

Bank reconciliation (`/Reconciliations`) compares a statement's ending balance with the movements you mark as cleared; it finalizes when the difference is zero or with a written reason, and locks the cleared movements. See [docs/TASK-050.md](docs/TASK-050.md).

## General ledger (double entry)

`/Accounting` (Finance only; cutover Admin only) adds a seeded Arabic chart of accounts, journal entries and a general ledger next to the operational modules, which stay the source of truth. Nothing is journaled until an Admin activates accounting at `/Accounting/Activation`: one opening entry carries cash/bank balances, inventory (`SUM(RemainingCost)`), customer and supplier ledger balances, outstanding advances and unpaid finalized payroll, balanced to opening equity. After that every purchase, sale (COGS from saved allocation costs), payment, cashed cheque, expense (by accounting treatment and category account), sorting/production (direct cost via a clearing account), advance, payroll accrual/payment, transfer and opening balance posts one balanced entry through `JournalPostingService` inside the same posting transaction; every cancellation posts a linked reversal. Operations dated before the cutover are rejected once accounting is active. Manual entries (balanced live and on the server, never on control accounts), the GL account statement and an integrity page that reconciles receivables, payables, inventory, advances, wages payable and each cash/bank account to the operational ledgers complete it. See [docs/TASK-051.md](docs/TASK-051.md).

## Fiscal periods and financial statements

Activation seeds the fiscal year of the cutover (calendar years, 12 monthly periods, no gaps or overlaps). `/Fiscal` (Finance) closes periods in order after they end; Admin locks, unlocks or reopens a period with a logged reason. `PeriodGuard` rejects, with an Arabic message, any posting dated in a closed/locked period or outside every fiscal year — from `JournalPostingService` and from every posting entry point (purchases, sales, sorting, production, payments, cheque cashing, expenses, payroll, advances, transfers, opening balances, manual entries) — and rejects cancelling or correcting a record of a closed period, asking for a correction in the current open period. The year-end wizard checks the periods, posts one entry closing every revenue and expense account into retained earnings, and locks the year; Admin reopens a year by reversal (nothing is deleted). `/FinancialReports` (Finance) shows the trial balance (opening / movement / closing, hide zero, parent roll-up), the income statement (net sales, cost of sales, gross and net profit, comparison and % of sales), the balance sheet (with current-period profit and an integrity warning), the general ledger report with drill-down to account statements and entries, and a profit consistency panel reconciling GL gross profit with the sales-COGS report. The dashboard shows current-period net profit and GL cash for Admin/Owner once accounting is active. Create the next fiscal year at `/Fiscal` before 1 January. See [docs/TASK-052.md](docs/TASK-052.md).

## Atomicity and concurrency

Posting uses a SQL Server serializable transaction and a transaction-owned `sp_getapplock`. The single posting lock deliberately serializes writes for this small factory, keeping validation and updates to stock, cost, lineage, finance and payroll atomic across processes. Rowversion columns provide additional EF concurrency checks. A failure rolls back the complete posting and clears tracked state.

Database sequences produce readable numbers without `MAX(Id)+1`; numbers can have gaps after rollback and are unique across concurrent operations. Invoice and payment request keys prevent repeated submissions from duplicating postings. Database foreign keys, unique indexes, decimal precision, check constraints, and restricted deletes protect persisted relationships.

## Workers and payroll

Record each scheduled working day as Present, Absent or PartialDay, plus overtime hours. Duplicate worker/date attendance is rejected. The payroll form explicitly asks for scheduled working days (default six) in a seven-day period. It requires that many attendance records for each active worker in the period; missing records are not silently assumed to mean absence.

Base wage and overtime rates are snapshotted in the calculation. Absence deduction is weekly wage ÷ working days × missed day fractions. Available advances are deducted up to earned pay; the remaining advance carries forward. A draft supports reviewed adjustments with reasons. Finalization reserves/deducts advances atomically and locks attendance for that payroll period. Marking paid is a separate expected-state action; replaying finalization cannot accidentally mark payroll paid. Finalized amounts never silently recalculate.

## Expenses, associations, dashboard and reports

Expense categories are configurable and separate from required accounting treatment: direct production, shared production overhead or period operating expense. Direct entries document paid costs already included in a finalized sorting/production operation, require a unique cost reference/confirmation, and cannot exceed its undocumented DirectCost balance; new entries link to the operation without selecting a batch. Historical optional source links remain preserved and validated for internal callers. They never capitalize inventory again. Shared overhead stays unallocated; period expense does not modify stock. Historical unknown expenses remain flagged until an explicit audited review, preserving originals. Financial reversals retain original records and do not revalue COGS. See [TASK-045](docs/TASK-045.md) for migration and verification.

Associations generate monthly installments, clamp payment days to the month's last day, record partial/full payments, prevent overpayment, and derive due/overdue/paid status. Their screens show total paid, remaining installments, next unpaid installment and payout month. Payout month is informational; this module does not implement a bank/cash account ledger.

The dashboard supports date ranges, today, last seven days and the current month. Current stock/debt/advance metrics are labelled current; trading, production and expense metrics use the selected period. Upcoming and overdue cheque/association commitments are listed.

Reports cover inventory, purchases, sales, sorting, production, waste/revenue, expenses, party balances, payroll, cheques, associations, attendance, advances, and monthly weighted prices. Date/material/party/worker/category filters apply to relevant reports. Price averages use SUM(KG × unit price) ÷ SUM(KG); missing prices display a dash. Most lists paginate by 50 records; the material workbench uses 30, and association cards use 12. Browser print is supported. A double-entry general ledger exists (TASK-051: chart of accounts, journal, account statement, reconciliation) with fiscal period closing and financial statements (TASK-052: trial balance, income statement, balance sheet, general ledger report); tax engine, cash-flow statement and valuation by net realizable value are not introduced.

TASK-047 adds saved sale unit-cost snapshots and Admin/Owner sale detail/report displays for revenue, COGS, gross profit and gross margin. COGS sums historical batch-allocation costs; partial sales leave unsold quantity/value intact, and market prices do not revalue prior sales. Sale-report summaries cover all matching lines across pages. Zero revenue has an undefined margin. Cancelled documents retain original audit amounts but are excluded by current status; this is not historical period closing or factory net profit. See [docs/TASK-047.md](docs/TASK-047.md) for migration `20261008133911_SaleAllocationUnitCost`, deployment, tests, changed files and manual steps. The application database was not migrated during implementation.

## Tests and verification

Material stock conversion verification (2026-10-23): **1,180 database checks** (including 69 new material stock checks), **94 HTTP checks**, **40 real browser checks** at desktop/mobile widths, clean build, and the decimal-workflow JavaScript regression. See [scope, commands and evidence](docs/material-stock/IMPLEMENTATION.md). All postings used disposable test databases; the application database was not changed.

Tests run inside the same project against a fresh SQL Server database named `PlasticFactory_Test_<GUID>`, apply the actual migrations, and remove only that test database afterward. The configured database is not used for test postings. The SQL login must be able to create/drop a test database; LocalDB supports this.

```powershell
dotnet build
dotnet run --no-build -- --self-test
```

Or run `./scripts/test.ps1`. The custom executable test runner returns a nonzero exit code on failure; it is not a `dotnet test`/xUnit project. It checks purchases, partial debt, sorting, waste, costing, multi-level/multi-source lineage, splitting, merging, FIFO/manual sales, rollback, payment/cheque behavior, association dates/payments, payroll snapshots/advances, cancellation, request replay, concurrent consumption and stock-ledger reconciliation.

TASK-047 verification: **805 database checks**, **26 MVC/SQL HTTP checks** via `python scripts/verify-sales-cogs-http.py`, and a clean build. The database runner includes legacy COGS migration upgrade/downgrade and invalid-evidence rejection using a separate disposable `PlasticFactory_CogsUpgrade_<GUID>` database. The HTTP harness also uses its own disposable database.

TASK-048 adds six Arabic RTL reporting sections under Reports: material/source gross profitability, monthly gross profitability, price variance, current inventory valuation and factory expense disclosure. Source attribution is explicitly estimated, partial realization is separate from current remaining stock, and same-stage prices use weighted averages and the previous calendar month. The user approved unclassified expense disclosure with unavailable operating result until classification is agreed. Historical closing and finalized net factory profit are not claimed. See [docs/TASK-048.md](docs/TASK-048.md) for precise scope/date/filter rules, changed files and manual verification.

Subsequent TASK-045 classification now supplies known period deductions and recorded-cost operating results when whole-factory completeness gates permit. Unknown historical treatment, unallocated overhead, cancelled-operation direct evidence and unresolved monthly signed movements keep approved results unavailable. This does not establish complete incurred expenses or finalized net profit.

TASK-045 verification: clean build, **1,015 actual database checks**, **38 expense MVC/SQL HTTP checks** via `python scripts/verify-expense-classification-http.py`, **52 reporting HTTP regressions** via `python scripts/verify-profitability-http.py`, and no pending model changes. TASK-045 migration `20261008143052_ExpenseClassification` adds nullable historical treatment fields and audited review/cost-link tables without reclassifying originals; downgrade refuses to discard used classification evidence. All tests used disposable databases, removed afterward; the application database was not migrated or modified.

Historical TASK-049 verification: `./scripts/test.ps1` passed **1,111 database checks**, including **96 new cross-month checks**, with zero build warnings/errors and no pending model changes. September opening and October purchases carry 23,000 material cost into November production; adding 3,000 direct gives 26,000 manufactured value, conserved as 20,000 COGS and 6,000 remaining inventory after November/December sales. Revenue 27,000 yields realized gross profit 7,000. Supplemental cases cover partial processing, stages, estimated lineage, expenses, historical cost, rounding, rollback and concurrent sale/production. No production defect correction or migration was needed; no application database was modified. The sellable-waste policy scenario remains explicitly blocked pending approval. [docs/TASK-049.md](docs/TASK-049.md) records coverage, executed log and remaining risks.

TASK-050 verification: clean build, **1,273 database checks** (71 new treasury checks in `Tests/Finance/TreasuryTests.cs`, including populated-database upgrade/downgrade of migration `20261208175937_TreasuryAndBankReconciliation`), no pending model changes. See [docs/TASK-050.md](docs/TASK-050.md).

TASK-051 verification: clean build, **1,503 database checks** (230 new accounting checks in `Tests/Accounting/AccountingTests.cs`, including the TASK-049 cross-month scenario re-run with accounting activated and 40 random mixed operations, all reconciliations at zero), no pending model changes; migration `20261208184558_AccountingGeneralLedger`. See [docs/TASK-051.md](docs/TASK-051.md).

TASK-052 verification: clean build, **1,733 database checks** (230 new fiscal period and statement checks in `Tests/Accounting/FiscalPeriodTests.cs`, including every posting type and cancellation rejected in a closed period, reopen/repost, year-end closing and reopening, statements after the cross-month scenario, concurrent closing vs posting, migration upgrade/downgrade), no pending model changes; migration `20261208185649_FiscalPeriodsAndFinancialStatements`. See [docs/TASK-052.md](docs/TASK-052.md).

TASK-053 verification: clean build, **1,854 database checks** (121 new stock count, adjustment, reorder alert and GL checks in `Tests/Inventory/StockControlTests.cs`, including populated-database upgrade and refused downgrade), no pending model changes; migration `20261208193600_StockCountsAdjustmentsAndReorderAlerts`. See [docs/TASK-053.md](docs/TASK-053.md).

TASK-054 verification: clean build, **1,937 database checks** (83 new commercial-terms checks in `Tests/Commercial/CommercialTermsTests.cs`: discount rounding and distribution, net totals in ledger/reports/GL, purchase discount in batch cost, due dates, aging with partial payments, credit block/override, price tiers and validity, populated-database upgrade and refused downgrade, Finance-only screens), no pending model changes; migration `20261208194548_CommercialTermsDiscountsCreditPriceLists`. See [docs/TASK-054.md](docs/TASK-054.md).

TASK-055 verification: clean build, **2,042 database checks** (105 new return checks in `Tests/Returns/ReturnTests.cs`: partial/multiple/LIFO returns, over-return and cancelled-original rejection, COGS/profit after returns, purchase return blocked when stock consumed, refunds, cancellation, rollback, replay, GL reconciliation, cross-month, concurrency, populated-database upgrade and refused downgrade), no pending model changes; migration `20261208202220_SalesAndPurchaseReturns`. See [docs/TASK-055.md](docs/TASK-055.md).

TASK-056 verification: clean build, **2,164 database checks** (122 new order checks in `Tests/Orders/OrderTests.cs`: conversions, partial and multiple fulfilments, tolerance, concurrent invoices on one line, cancellation restore, status guards, expiry, no stock/ledger/cash effect, replay idempotency, Employee blocked). Run only these with `dotnet run -- --self-test-orders`.

TASK-058 verification: clean build, **2,356 database checks** (192 new in `Tests/Export/ExportTests.cs`: Arabic amount in words, workbook structure, filters, all-rows and 50,000-row cap, Employee exports without cost columns, every PDF type, cancelled watermark, print log, thermal flag, logo validation). Run only these with `dotnet run -- --self-test-export`.

See `VERIFICATION.md` for the executed UI acceptance scenarios and test results. See `REFACTORING.md` for the structural changes. The structural refactor itself required no SQL schema change; the later `PreserveExpenseNotes` migration adds one expense-notes column to fix a form persistence omission.

## Excel export and printable PDF documents

Every list and report has a "تصدير Excel" button (RTL workbook, Arabic headers, money `#,##0.00`, KG `#,##0.000`, frozen header, totals, filters used and Cairo generation time). It exports **all** rows matching the screen's filters up to 50,000 (a clear Arabic message appears above the table when truncated); Employees only get the stock exports and without cost or value columns. Admin/Owner can print or download official A4 RTL PDFs (QuestPDF Community, embedded Cairo font) for sale invoices, purchase receiving notes, payment / cheque / expense vouchers, party statements, production and sorting reports (internal cost table on request), payroll sheets and payslips, return notes, quotations and orders, each with the company header and logo from `/CompanySettings`, the total in Arabic words, a diagonal "ملغي" watermark for cancelled documents and a stored print count ("طبعة رقم N"). An optional 80 mm thermal receipt is behind a company-settings flag. See [docs/TASK-058.md](docs/TASK-058.md).

## Operating assumptions and future extensions

- Business dates use the Cairo timezone; audit timestamps are UTC.
- Money is EGP, physical stock is KG, and opening debt entry is nonnegative.
- The owner selects correct input/output materials and configurable stages; the application does not hard-code plastic-specific manufacturing recipes.
- The proportional lineage and weight-based costing strategies implement the confirmed MVP rules.
- No negative stock or unaudited direct quantity editing is exposed.
- Administrative user provisioning is a command; account-management screens, measured manual lineage, explicit all-discarded runs, import/export and per-resource posting locks can be added if operational needs require them.


## Editing and deleting associations

Each association and installment exposes edit/delete actions. Association edits can optionally apply a revised amount/schedule to wholly unpaid installments; paid or partially paid installments retain their values. Individual installment amounts cannot fall below recorded payments. Changing duration adds new rounds or moves unpaid trailing rounds to trash; paid trailing rounds require an explicit individual decision. Previously deleted rounds are never silently recreated.

Deletion is recoverable. The `RecoverableAssociationDeletion` migration adds `IsDeleted` flags to associations and installments, defaulting existing rows to active. Query filters exclude deleted records and their payments from active summaries, reports and alerts. Trash/restore retains original payments and installment numbers. Restoring a whole association does not revive installments previously deleted individually. Version checks reject stale edits/deletion previews; payment posting updates versions. All mutations use the existing serialized transaction boundary.

