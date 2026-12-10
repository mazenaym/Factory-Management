# TASK-058 — Excel export and official printable PDF documents

Implemented 10 December 2026 (Africa/Cairo). Builds on every earlier module: exports reuse the existing read services and the
PDFs read the posted documents; nothing here posts stock, ledger, cash or journal entries.

## Part A — Excel (ClosedXML 0.105.1)

- `ExportService` builds one RTL worksheet from an `ExportTable` (typed columns: text, money `#,##0.00`, KG `#,##0.000`, number,
  percent, integer, unit cost, real dates `yyyy-mm-dd`). Layout: title row, the filters used, the generation time in Cairo time,
  a bold frozen header row with auto-filter, auto-fitted columns and a totals row (static sums, only for columns marked `Total`).
  Text that starts with `=`, `+`, `-` or `@` is stored as text, never as a formula.
- `ExportQueryService` turns the **same filters as the screen** into tables by calling the existing services
  (`ReportService`, `DocumentReadService`, `ProfitabilityReportService`, inventory, ledger, financial statements, aging, stock counts,
  returns, orders, …). The services gained an optional `pageSize` so an export fetches **all** matching rows instead of the 50 of the
  screen; screens still use 50.
- `ExportController` (`/Export/...`): GET only, `[Authorize]`; every action is `Finance` (Admin/Owner) except **Inventory, Batches
  and LowStock**, which Employees can open. Those three drop every finance column (`ExportTable.WithoutFinance()`): value, average
  cost, batch cost, prices and suppliers. Report-based exports use the same column-name heuristic.
- **Cap:** at most **50,000 rows**. Above that the first 50,000 rows are exported, a red Arabic message is written above the table
  ("تنبيه: النتائج تتجاوز الحد الأقصى ٥٠٬٠٠٠ صف…") and the response carries `X-Export-Truncated: true`. Narrow the filters to get the rest.
- Buttons: the `_ExportButton` partial ("تصدير Excel") forwards the page's current query string (except `page`) to the matching
  export action. It is on the inventory, batches, items, workers, stock alerts, stock counts / variance / shrinkage, purchases,
  sales, sorting, production, expenses, payments, cheques, payroll, attendance, worker advances, associations, party balances,
  party statements and payments, treasury statement / daily, journal, ledger, trial balance, income statement, balance sheet,
  general ledger, aging, returns lists and reports, orders, the reports hub and the profitability reports.
- **Not covered (by design / known):** the Accounts "Balances" tab exports customers and suppliers together (the tab is not applied);
  the Customers / Suppliers index lists have no export of their own (use the party statement and payments exports); Treasury
  index/transfers, price-list variance and the attendance day sheet have no export.

## Part B — Official PDF documents (QuestPDF 2026.9.2)

### Licence
QuestPDF is used under the **Community licence** (`QuestPDF.Settings.License = LicenseType.Community`). It is free for
organisations under the revenue threshold published by QuestPDF; a company above it must buy a licence. Check
<https://www.questpdf.com/license/> before deploying commercially. Nothing else about the licence is configured in code.

### Arabic
Cairo Regular and Bold are **embedded resources** (`Fonts.cairo-400.ttf`, `Fonts.cairo-700.ttf` from `wwwroot/fonts/cairo`) and
registered at start-up, so PDFs do not depend on fonts installed on the server. Arabic shaping, right-to-left layout
(`ContentFromRightToLeft`), mixed Arabic / Latin numbers and the diagonal watermark were verified by rendering sample pages
(`dotnet run -- --pdf-sample <folder>` writes `sample.pdf`, page PNGs and `thermal.pdf`). Because Arabic renders correctly, the
fallback to print-optimised HTML was **not** needed; the browser print views stay as they were.

### Company settings
`/CompanySettings` (Admin/Owner) edits the single `CompanySettings` row: name, activity, address, phones, commercial register, tax
number, logo, footer text, invoice terms and the thermal-receipt flag. The logo must be a real PNG or JPEG (checked by file
signature, not by extension), at most 512 KB; anything else (SVG, GIF, executables, empty files) is rejected. Saving without a new
logo keeps the old one.

### Documents (`GET /Documents/Pdf?type=&id=&download=&from=&to=&lineId=&cost=&thermal=`, Admin/Owner)
A4, RTL, logo and company header, number, date, party, lines, totals, **total in Arabic words**, notes, signature boxes and
"صفحة x من y". Types: `sale-invoice`, `purchase-receipt`, `payment` (سند قبض / سند صرف by direction, `RCT-` / `PMT-` numbers),
`cheque` (cashed cheques), `expense`, `statement` (date range, previous balance and running balance), `production`, `sorting`,
`payroll-sheet`, `payroll-slip` (`lineId` = payroll line), `sale-return`, `purchase-return` (credit / debit notes), `quotation`,
`sales-order`, `purchase-order`.

- Sale invoices and purchase receiving notes show weights, price, discount and net, and **never cost, COGS or profit**
  (asserted by a test that scans the whole document).
- Production / sorting reports include the cost table only with `cost=true` **and** an Admin/Owner, and it is labelled "داخلي".
- Cancelled documents carry a diagonal **"ملغي"** watermark and the cancellation reason.
- Every print or download is stamped "طبعة رقم N" in the footer and recorded in `DocumentPrintLog` (document type and id, number,
  user, time, print number, whether it was a download). The response carries `X-Print-Number`.
- File names are built by `PrintFileName.Make`: only letters, digits, spaces and `. _ -`.
- Buttons "طباعة PDF" and "تحميل" (`_PdfButtons`) are on the sale, purchase, sorting, production, expense, payroll, return, order and
  cheque details pages and on the party account pages (statement, per-payment vouchers).
- **80 mm thermal receipt** (`thermal=true`) for payment receipts and cheque vouchers only, and only after the feature flag
  `ThermalReceiptEnabled` is switched on in the company settings; otherwise it is refused.

### Amount in words
`ArabicNumberToWords.Egp(decimal)` → "فقط … جنيهاً مصرياً لا غير": piasters are rounded to 2 places (away from zero), negative
amounts are rejected, and gender, dual and plural follow the counted noun (جنيه / قرش): `1` جنيه مصري واحد, `2` جنيهان مصريان,
`3..10` جنيهات مصرية, `11..99` جنيهاً مصرياً, `100` مائة جنيه مصري, `2000` ألفا جنيه مصري, `2,000,000` مليونا جنيه مصري.
`Number(long, feminine)` gives the plain numeral.

## Data

Migration `20261209224242_CompanySettingsAndPrintLog`: `CompanySettings` and `DocumentPrintLog` (index on type + id) only.

**Migration repair.** While generating it, the TASK-057 migration `20261209215532_AttendanceDailyRegister` turned out to be missing
(untracked file removed by an `ef migrations remove`), although its columns were in the model and the snapshot. It was recreated
with the same id: it adds `Worker.JobTitle/Shift` and `Attendance.LateMinutes/Deduction/Shift` guarded by `COL_LENGTH`, so databases that
already have the columns are unaffected. `OrderTests` migrates to that id.

## Tests (`Tests/Export/ExportTests.cs`, 192 checks)

`dotnet run -- --self-test-export` runs only these; they also run inside `--self-test` (2,356 checks, all passing).

- Amount in words: 0, 1, 2, 3, 10, 11, 12, 100, 200, 1,000, 2,000, 11,000, 1,000,000, 2,000,000, 1,234,567, piasters
  (0.01, 0.02, 0.05, 0.50, 1.01, 10.10, 1000.50, 2000.25), rounding, negatives, feminine and a 0..1000 sweep.
- Workbook opened with ClosedXML: title, filters, Cairo time, bold frozen header, number formats, real dates, totals, text
  injection, cap message at 50,000 rows, Employee column removal.
- Seeded scenario (purchase, production, discounted sales, payments, cheque, expense, payroll, return, quotation): rows and totals,
  filters respected (dates, party, text), all 121 cheques exported when the screen shows 50, Employee endpoints without cost columns.
- PDFs: every type returns `%PDF` bytes with `application/pdf`; 404 / 400 cases; print log 1, 2, 3…; no cost on invoices; internal
  cost tables only on request; cancelled watermark and reason; thermal flag; running balance equals the ledger; A4 page renders.
- Authorization attributes: GET only, `Finance` policy, no anonymous action, only Inventory / Batches / LowStock open to Employees.
- Logo validation: PNG / JPG accepted; SVG, GIF, executable, empty and oversize rejected.

## Notes

- `dotnet build` reports NU1903 (a vulnerable transitive `System.Security.Cryptography.Pkcs` pulled by ClosedXML / QuestPDF).
  It is a warning, not an error; pin a patched version when one is published for the target framework.
- The tests create and drop their own databases on the configured SQL Server.
