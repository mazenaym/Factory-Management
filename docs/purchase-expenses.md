# Additional incoming expenses

Implemented 2026-10-23. Purchase creation accepts optional expense rows (category, description, amount and payment method). The purchase and expenses commit atomically under the existing purchase request key. Replaying an unchanged purchase cannot duplicate expenses; existing fingerprints for purchases without expenses remain compatible.

Expenses use the existing accounting ledger, classified as period operating expenses. `Expense.PurchaseDocumentId` records receipt context separately from direct production cost links. They do not change invoice totals, supplier balances, payments, stock quantities, inventory cost, KG price or historical COGS.

Purchase details show the linked expenses and their current net amount. Additional expenses can be recorded later from the purchase details. Saved corrections use the existing audited reversal and replacement flow, retaining the receipt link. Cancelling the purchase preserves separately paid expenses; reversal is explicit.

Accounts show a category breakdown for the current month through today. The expense register supports date/category filters and totals all matching movements before pagination. Original amounts and negative reversals use their own event dates, including reversals of prior-month expenses. Expense details and the register retain the incoming receipt reference. Existing expense categories are reused and managed from the existing categories screen.

## Database

Migration `20261023120627_PurchaseAdditionalExpenses` adds one nullable column, its index and a restrictive foreign key. Existing expenses retain null receipt context. Downgrade refuses to discard used purchase links.

Applied this migration to the configured application database on 2026-10-23 after verification. No test postings were made there. The application was already running under Visual Studio and its assembly was locked; verification used the `PurchaseExpenses` build configuration. Restart/rebuild the Visual Studio application to load the implementation.

## Verification

- Build passed using `dotnet build PlasticFactoryManagement.csproj --configuration PurchaseExpenses --no-restore -p:UseAppHost=false`.
- SQL self-test: **1,202 checks**, including **22 additional expense checks**, via `dotnet bin/PurchaseExpenses/net10.0/PlasticFactoryManagement.dll --self-test`.
- `python scripts/verify-purchase-expenses.py`: **15 MVC/SQL checks** and **30 real browser checks**, including desktop/mobile layouts, row addition/removal, precise amounts, separate invoice totals, server validation redisplay, atomic save, request replay, receipt links and accounting category summaries. Uses and removes its own disposable LocalDB database; requires Playwright on `NODE_PATH`.
- `node --experimental-vm-modules scripts/verify-decimal-workflow.cjs`: passed existing purchase totals/payment/precision regression.
- EF model check: no pending model changes.
- Logs/screenshots under `.artifacts/purchase-expenses*` (ignored generated artifacts).

The build reports existing NU1902/NU1903 advisories for `System.Security.Cryptography.Pkcs` 9.0.4. Dependencies were left unchanged to keep this work scoped to incoming expenses.
