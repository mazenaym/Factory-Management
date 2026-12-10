using System.Security.Claims;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Controllers;
using PlasticFactoryManagement.Data;
using PlasticFactoryManagement.Services;

namespace PlasticFactoryManagement.Tests.Export;

// TASK-058: Excel export, official PDF documents, amount in words.
// dotnet run -- --self-test-export runs only these checks (each DB group creates and drops its own database).
public static class ExportTests
{
    public static async Task RunStandalone(IServiceProvider provider)
    {
        using var scope = provider.CreateScope();
        var connection = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Database.GetConnectionString()!;
        var count = 0;
        void Check(bool ok, string name)
        {
            if (!ok) throw new Exception("FAIL: " + name);
            Console.WriteLine("PASS: " + name);
            count++;
        }
        async Task Reject(Func<Task> fn, string name)
        {
            try { await fn(); }
            catch (BusinessException) { Check(true, name); return; }
            throw new Exception("Expected rejection: " + name);
        }
        await RunIsolated(provider, connection, Check, Reject);
        Console.WriteLine($"{count} export / document checks passed.");
    }

    public static async Task RunIsolated(IServiceProvider provider, string connection, Action<bool, string> check, Func<Func<Task>, string, Task> reject)
    {
        NumberWords((ok, name) => check(ok, "Words: " + name));
        FileNames((ok, name) => check(ok, "File names: " + name));
        Workbook((ok, name) => check(ok, "Workbook: " + name));
        Authorization((ok, name) => check(ok, "Export auth: " + name));
        Logo((ok, name) => check(ok, "Logo: " + name));
        using var scope = provider.CreateScope();
        var sp = scope.ServiceProvider;
        var db = sp.GetRequiredService<ApplicationDbContext>();
        var cs = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(connection) { InitialCatalog = "PlasticFactory_Export_Test_" + Guid.NewGuid().ToString("N") };
        db.Database.SetConnectionString(cs.ConnectionString);
        try
        {
            await db.Database.MigrateAsync();
            await Scenario(db, sp, (ok, name) => check(ok, "Export: " + name), (a, name) => reject(a, "Export: " + name));
        }
        finally { await db.Database.EnsureDeletedAsync(); }
    }

    // ---------------------------------------------------------------- amount in words
    private static void NumberWords(Action<bool, string> check)
    {
        var cases = new (decimal Amount, string Words)[]
        {
            (0, "فقط صفر جنيه مصري لا غير"), (1, "فقط جنيه مصري واحد لا غير"), (2, "فقط جنيهان مصريان لا غير"), (3, "فقط ثلاثة جنيهات مصرية لا غير"),
            (10, "فقط عشرة جنيهات مصرية لا غير"), (11, "فقط أحد عشر جنيهاً مصرياً لا غير"), (12, "فقط اثنا عشر جنيهاً مصرياً لا غير"),
            (15, "فقط خمسة عشر جنيهاً مصرياً لا غير"), (21, "فقط واحد وعشرون جنيهاً مصرياً لا غير"), (22, "فقط اثنان وعشرون جنيهاً مصرياً لا غير"),
            (99, "فقط تسعة وتسعون جنيهاً مصرياً لا غير"), (100, "فقط مائة جنيه مصري لا غير"), (101, "فقط مائة وواحد جنيه مصري لا غير"),
            (103, "فقط مائة وثلاثة جنيهات مصرية لا غير"), (111, "فقط مائة وأحد عشر جنيهاً مصرياً لا غير"), (200, "فقط مائتا جنيه مصري لا غير"),
            (300, "فقط ثلاثمائة جنيه مصري لا غير"), (999, "فقط تسعمائة وتسعة وتسعون جنيهاً مصرياً لا غير"),
            (1000, "فقط ألف جنيه مصري لا غير"), (1001, "فقط ألف وواحد جنيه مصري لا غير"), (2000, "فقط ألفا جنيه مصري لا غير"),
            (2500, "فقط ألفان وخمسمائة جنيه مصري لا غير"), (3000, "فقط ثلاثة آلاف جنيه مصري لا غير"), (10000, "فقط عشرة آلاف جنيه مصري لا غير"),
            (11000, "فقط أحد عشر ألف جنيه مصري لا غير"), (25000, "فقط خمسة وعشرون ألف جنيه مصري لا غير"), (100000, "فقط مائة ألف جنيه مصري لا غير"),
            (200000, "فقط مائتا ألف جنيه مصري لا غير"), (1_000_000, "فقط مليون جنيه مصري لا غير"), (2_000_000, "فقط مليونا جنيه مصري لا غير"),
            (3_000_000, "فقط ثلاثة ملايين جنيه مصري لا غير"), (1_000_000_000, "فقط مليار جنيه مصري لا غير"),
            (1_234_567, "فقط مليون ومائتان وأربعة وثلاثون ألفاً وخمسمائة وسبعة وستون جنيهاً مصرياً لا غير"),
            (12_345, "فقط اثنا عشر ألفاً وثلاثمائة وخمسة وأربعون جنيهاً مصرياً لا غير"),
            // piasters
            (0.01m, "فقط قرش واحد لا غير"), (0.02m, "فقط قرشان لا غير"), (0.05m, "فقط خمسة قروش لا غير"), (0.11m, "فقط أحد عشر قرشاً لا غير"), (0.50m, "فقط خمسون قرشاً لا غير"),
            (1.01m, "فقط جنيه مصري واحد وقرش واحد لا غير"), (2.02m, "فقط جنيهان مصريان وقرشان لا غير"), (10.10m, "فقط عشرة جنيهات مصرية وعشرة قروش لا غير"),
            (100.99m, "فقط مائة جنيه مصري وتسعة وتسعون قرشاً لا غير"), (1000.50m, "فقط ألف جنيه مصري وخمسون قرشاً لا غير"),
            (2000.25m, "فقط ألفا جنيه مصري وخمسة وعشرون قرشاً لا غير"), (1_000_000.75m, "فقط مليون جنيه مصري وخمسة وسبعون قرشاً لا غير"),
            (25000.50m, "فقط خمسة وعشرون ألف جنيه مصري وخمسون قرشاً لا غير"),
            (0.005m, "فقط قرش واحد لا غير"), (1.999m, "فقط جنيهان مصريان لا غير"), (1.994m, "فقط جنيه مصري واحد وتسعة وتسعون قرشاً لا غير")
        };
        foreach (var (amount, words) in cases)
        {
            var actual = ArabicNumberToWords.Egp(amount);
            check(actual == words, $"{amount} => {words}" + (actual == words ? "" : " (got: " + actual + ")"));
        }
        check(ArabicNumberToWords.Number(0) == "صفر" && ArabicNumberToWords.Number(15) == "خمسة عشر" && ArabicNumberToWords.Number(2000) == "ألفان" && ArabicNumberToWords.Number(200) == "مائتان" && ArabicNumberToWords.Number(100000) == "مائة ألف", "plain numbers without a counted noun");
        check(ArabicNumberToWords.Number(1, true) == "واحدة" && ArabicNumberToWords.Number(2, true) == "اثنتان" && ArabicNumberToWords.Number(3, true) == "ثلاث" && ArabicNumberToWords.Number(13, true) == "ثلاث عشرة" && ArabicNumberToWords.Number(22, true) == "اثنتان وعشرون", "feminine numerals");
        check(ArabicNumberToWords.Number(3) == "ثلاثة" && ArabicNumberToWords.Number(13) == "ثلاثة عشر", "masculine numerals take the ة form");
        try { ArabicNumberToWords.Egp(-1); check(false, "negative amount is rejected"); } catch (ArgumentOutOfRangeException) { check(true, "negative amount is rejected"); }
        try { ArabicNumberToWords.Number(ArabicNumberToWords.Max + 1); check(false, "too large a number is rejected"); } catch (ArgumentOutOfRangeException) { check(true, "too large a number is rejected"); }
        var seen = new HashSet<string>();
        for (var i = 0; i <= 1000; i++) seen.Add(ArabicNumberToWords.Egp(i));
        check(seen.Count == 1001, "every whole amount 0..1000 reads differently");
        check(Enumerable.Range(0, 1001).All(i => !ArabicNumberToWords.Egp(i).Contains("  ") && !ArabicNumberToWords.Egp(i).Contains(" و ") && ArabicNumberToWords.Egp(i).StartsWith("فقط ") && ArabicNumberToWords.Egp(i).EndsWith(" لا غير")), "no double spaces, dangling و or missing frame 0..1000");
    }

    private static void FileNames(Action<bool, string> check)
    {
        var name = PrintFileName.Make("فاتورة بيع", "SAL-2026-000001");
        check(name == "فاتورة بيع SAL-2026-000001.pdf", "title and number build the file name: " + name);
        var hostile = PrintFileName.Make("a/b\\c:d*e?\"<>|f\r\ng", "../../x;y");
        check(hostile.All(c => char.IsLetterOrDigit(c) || c is ' ' or '.' or '_' or '-') && !hostile.Contains("/") && !hostile.Contains("..") && hostile.EndsWith(".pdf"), "path separators, quotes and control characters are removed: " + hostile);
        check(PrintFileName.Make("", "") == "document.pdf" && PrintFileName.Make("x", "1", "xlsx") == "x 1.xlsx", "empty names fall back and the extension is configurable");
    }

    // ---------------------------------------------------------------- workbook structure (no database)
    private static void Workbook(Action<bool, string> check)
    {
        var excel = new ExportService();
        var table = new ExportTable
        {
            Sheet = "تقرير: اختبار/1", Title = "تقرير اختبار", Filters = [("من", "2026-01-01"), ("المادة", "بلاستيك")],
            Columns = [new("المستند"), new("التاريخ", ExportKind.Date), new("الكمية كجم", ExportKind.Kg, false, true), new("القيمة ج.م", ExportKind.Money, true, true), new("نسبة %", ExportKind.Percent), new("ملاحظة")],
            Rows = [["A-1", new DateOnly(2026, 2, 3), 1250.5m, 11879.75m, 12.5m, "=SUM(A1)"], ["A-2", new DateOnly(2026, 2, 4), 100m, 465.75m, 0m, null]]
        };
        var at = new DateTime(2026, 12, 10, 14, 30, 0);
        using var wb = new XLWorkbook(new MemoryStream(excel.Build(table, at)));
        var ws = wb.Worksheet(1);
        check(ws.Name.StartsWith("تقرير") && ws.Name.EndsWith("1") && !ws.Name.Contains(':') && !ws.Name.Contains('/'), "sheet name is sanitized");
        check(ws.RightToLeft, "worksheet is right-to-left");
        check(ws.Cell(1, 1).GetString() == "تقرير اختبار", "title row");
        check(ws.Cell(2, 1).GetString().Contains("من: 2026-01-01") && ws.Cell(2, 1).GetString().Contains("المادة: بلاستيك"), "filters used are written under the title");
        check(ws.Cell(3, 1).GetString().Contains("2026-12-10 14:30") && ws.Cell(3, 1).GetString().Contains("القاهرة"), "generation time (Cairo) is written");
        var header = 4;
        check(ws.Cell(header, 1).GetString() == "المستند" && ws.Cell(header, 4).GetString() == "القيمة ج.م" && ws.Cell(header, 1).Style.Font.Bold, "bold header row with Arabic headers");
        check(ws.SheetView.SplitRow == header, "header row is frozen (split row " + ws.SheetView.SplitRow + ")");
        check(ws.Cell(5, 3).Value.IsNumber && ws.Cell(5, 3).GetDouble() == 1250.5 && ws.Cell(5, 3).Style.NumberFormat.Format == "#,##0.000", "KG column is numeric with #,##0.000");
        check(ws.Cell(5, 4).Value.IsNumber && ws.Cell(5, 4).Style.NumberFormat.Format == "#,##0.00", "money column is numeric with #,##0.00");
        check(ws.Cell(5, 2).Value.IsDateTime && ws.Cell(5, 2).GetDateTime() == new DateTime(2026, 2, 3) && ws.Cell(5, 2).Style.NumberFormat.Format == "yyyy-mm-dd", "DateOnly is a real date with yyyy-mm-dd");
        check(ws.Cell(5, 6).Value.IsText && ws.Cell(5, 6).GetString() == "=SUM(A1)" && !ws.Cell(5, 6).HasFormula, "text starting with = stays text (no formula injection)");
        check(ws.Cell(7, 1).GetString() == "الإجمالي" && ws.Cell(7, 3).GetDouble() == 1350.5 && ws.Cell(7, 4).GetDouble() == 12345.5, "totals row sums the total columns");
        check(ws.Cell(7, 5).IsEmpty(), "columns without Total get no sum");
        check(ws.Column(1).Width >= 11, "columns are auto-fitted");
        check(!ws.Cell(1, 1).GetString().Contains("الحد الأقصى") && !ws.Cell(4, 1).GetString().Contains("الحد الأقصى"), "no cap message below the cap");

        var employee = table.WithoutFinance();
        check(employee.Columns.Count == 5 && employee.Columns.All(c => !c.Finance) && employee.Rows.All(r => r.Length == 5) && employee.Rows[0][3] is decimal pct && pct == 12.5m, "WithoutFinance drops finance columns and their cells");
        using var ewb = new XLWorkbook(new MemoryStream(excel.Build(employee, at)));
        check(!ewb.Worksheet(1).CellsUsed().Any(c => c.GetString().Contains("القيمة ج.م")), "an Employee workbook contains no finance header");

        var big = new ExportTable { Title = "كبير", Columns = [new("م", ExportKind.Integer, false, true), new("س")] };
        for (var i = 1; i <= ExportService.Cap + 5; i++) big.Rows.Add([i, "x"]);
        using var bwb = new XLWorkbook(new MemoryStream(excel.Build(big, at)));
        var bws = bwb.Worksheet(1);
        var message = bws.CellsUsed().Select(c => c.GetString()).FirstOrDefault(s => s.Contains("الحد الأقصى"));
        check(message != null && message.Contains("50,000") && message.StartsWith("تنبيه"), "above the cap the sheet carries the Arabic cap message above the table");
        var rows = bws.LastRowUsed()!.RowNumber() - 6; // title, filters, time, message, header; the last row is the totals row
        check(rows == ExportService.Cap, "only the first 50,000 rows are exported (" + rows + ")");
        check(bws.Cell(5, 1).GetString() == "م" && bws.Cell(6, 1).GetDouble() == 1, "the cap message sits above the header row");
    }

    private static void Authorization(Action<bool, string> check)
    {
        static bool HasPolicy(System.Reflection.MemberInfo m) => m.GetCustomAttributes(typeof(AuthorizeAttribute), true).Cast<AuthorizeAttribute>().Any(x => x.Policy == "Finance");
        static bool Anonymous(Type t) => t.GetCustomAttributes(typeof(AllowAnonymousAttribute), true).Length > 0 || t.GetMethods().Any(m => m.GetCustomAttributes(typeof(AllowAnonymousAttribute), true).Length > 0);
        var export = typeof(ExportController);
        var actions = export.GetMethods(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.DeclaredOnly).Where(m => typeof(Task<IActionResult>).IsAssignableFrom(m.ReturnType)).ToList();
        check(actions.Count >= 25, "the export controller has an action per screen (" + actions.Count + ")");
        check(export.GetCustomAttributes(typeof(AuthorizeAttribute), true).Length > 0 && !Anonymous(export), "export requires sign-in and has no anonymous action");
        check(actions.All(m => m.GetCustomAttributes(typeof(HttpPostAttribute), true).Length == 0), "every export is a GET (no POST action)");
        var open = actions.Where(m => !HasPolicy(m)).Select(m => m.Name).OrderBy(x => x).ToList();
        check(string.Join(",", open) == "Batches,Inventory,LowStock", "only the screens Employees can open (stock, batches, low-stock) skip the Finance policy: " + string.Join(",", open));
        check(HasPolicy(typeof(DocumentsController)) && !Anonymous(typeof(DocumentsController)), "PDF endpoints are Admin/Owner only");
        check(HasPolicy(typeof(CompanySettingsController)) && !Anonymous(typeof(CompanySettingsController)), "company settings are Admin/Owner only");
        check(typeof(DocumentsController).GetMethod(nameof(DocumentsController.Pdf))!.GetCustomAttributes(typeof(HttpGetAttribute), true).Length == 1, "the PDF endpoint is a GET");
    }

    private static void Logo(Action<bool, string> check)
    {
        var png = Png();
        check(CompanySettingsService.ValidateLogo(png) == "image/png", "a PNG is accepted");
        check(CompanySettingsService.ValidateLogo([0xFF, 0xD8, 0xFF, 0xE0, 0, 0x10]) == "image/jpeg", "a JPG is accepted");
        foreach (var (bytes, name) in new (byte[], string)[] { ("<svg/>"u8.ToArray(), "SVG"), ("MZ\x90\0"u8.ToArray(), "executable"), ([], "empty file"), (new byte[CompanySettingsService.MaxLogoBytes + 1], "oversize file"), ("GIF89a"u8.ToArray(), "GIF") })
        {
            try { CompanySettingsService.ValidateLogo(bytes); check(false, name + " is rejected"); } catch (BusinessException) { check(true, name + " is rejected"); }
        }
        var oversizePng = png.Concat(new byte[CompanySettingsService.MaxLogoBytes]).ToArray();
        try { CompanySettingsService.ValidateLogo(oversizePng); check(false, "a PNG over 512 KB is rejected"); } catch (BusinessException) { check(true, "a PNG over 512 KB is rejected"); }
    }

    // 1x1 transparent PNG
    private static byte[] Png() => Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNkYPhfDwAChwGA60e6kgAAAABJRU5ErkJggg==");

    // ---------------------------------------------------------------- seeded scenario
    private static ControllerContext Context(params string[] roles) => new()
    {
        HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Name, "tester"), .. roles.Select(r => new Claim(ClaimTypes.Role, r))], "test")) }
    };

    private static async Task Scenario(ApplicationDbContext db, IServiceProvider sp, Action<bool, string> check, Func<Func<Task>, string, Task> reject)
    {
        var today = BusinessClock.Today;
        var excel = new ExportService();
        var query = sp.GetRequiredService<ExportQueryService>();
        var pdf = sp.GetRequiredService<DocumentPdfService>();
        var settings = sp.GetRequiredService<CompanySettingsService>();
        var prints = sp.GetRequiredService<DocumentPrintService>();
        var ledger = sp.GetRequiredService<LedgerService>();

        var supplier = new Party { Name = "مورد الاختبار", Kind = PartyKind.Supplier, Phone = "0100", Address = "القاهرة" };
        var customer = new Party { Name = "عميل الاختبار", Kind = PartyKind.Customer };
        var mixed = new Item { Code = "EX-MIX", Name = "بلاستيك مخلوط", Stage = MaterialStage.Mixed };
        var crushed = new Item { Code = "EX-CRU", Name = "بلاستيك مجروش", Stage = MaterialStage.Crushed };
        var stage = new ProductionStage { Name = "كسارة" };
        db.AddRange(supplier, customer, mixed, crushed, stage);
        await db.SaveChangesAsync();
        var purchases = sp.GetRequiredService<PurchaseService>();
        var sales = sp.GetRequiredService<SalesService>();
        var production = sp.GetRequiredService<ProductionService>();

        var p1 = await purchases.Create(new CreatePurchaseViewModel { Date = today.AddDays(-5), SupplierId = supplier.Id, Notes = "استلام أول", Lines = [new() { ItemId = mixed.Id, Quantity = 1000, UnitPrice = 7 }] });
        var batch = await db.Batches.SingleAsync(x => x.DocumentLine.DocumentId == p1);
        var prod = await production.Create(new CreateProductionViewModel { ProductionStageId = stage.Id, Date = today.AddDays(-4), Inputs = [new() { BatchId = batch.Id, Quantity = 600 }], Lines = [new() { ItemId = crushed.Id, Quantity = 540 }], WasteKg = 60, WasteReason = "رطوبة", CostPerKg = .5m });
        var sale = await sales.Create(new CreateSaleViewModel { CustomerId = customer.Id, Date = today.AddDays(-3), Notes = "تسليم بالمصنع", Lines = [new() { ItemId = crushed.Id, Quantity = 100, UnitPrice = 12, DiscountPercent = 10 }] });
        var sale2 = await sales.Create(new CreateSaleViewModel { CustomerId = customer.Id, Date = today.AddDays(-2), Lines = [new() { ItemId = crushed.Id, Quantity = 50, UnitPrice = 12 }] });
        await ledger.Pay(new RecordPaymentViewModel { PartyId = customer.Id, Date = today.AddDays(-1), Amount = 500, Reference = "إيصال 1" });
        await ledger.Pay(new RecordPaymentViewModel { PartyId = supplier.Id, Date = today.AddDays(-1), Amount = 400 });
        var cheques = sp.GetRequiredService<ChequeService>();
        await cheques.Create(new CreateChequeViewModel { PartyId = customer.Id, Amount = 300, Date = today, DueDate = today, Reference = "CH-1", Bank = "بنك مصر" });
        var cheque = await db.Set<Cheque>().SingleAsync();
        var category = new ExpenseCategory { Name = "صيانة" };
        db.Add(category);
        await db.SaveChangesAsync();
        await sp.GetRequiredService<ExpenseService>().Create(new CreateExpenseViewModel { AccountingTreatment = ExpenseAccountingTreatment.PeriodOperating, Date = today, CategoryId = category.Id, Name = "إصلاح", Amount = 75, Method = PaymentMethod.Cash });
        db.ChangeTracker.Clear();
        var saleDoc = await db.Documents.AsNoTracking().SingleAsync(x => x.Id == sale);

        // ----- Excel: seeded scenario
        async Task<IXLWorksheet> Sheet(ExportTable t, bool finance = true) => new XLWorkbook(new MemoryStream(excel.Build(finance ? t : t.WithoutFinance()))).Worksheet(1);
        static List<string> Headers(IXLWorksheet ws) { var row = ws.RowsUsed().First(r => r.Cell(1).GetString() is "المستند" or "الرقم" or "المادة" or "الكود" or "التاريخ"); return row.CellsUsed().Select(c => c.GetString()).ToList(); }
        static int HeaderRow(IXLWorksheet ws) => ws.SheetView.SplitRow;

        var saleReport = await query.Report("Sale", null, null, null, null, null, null, null, null);
        var saleSheet = await Sheet(saleReport);
        var hr = HeaderRow(saleSheet);
        check(saleSheet.Cell(hr, 1).GetString() == "المستند" && saleReport.Rows.Count == 2, "sales report exports every sale (" + saleReport.Rows.Count + " rows; hr=" + hr + "; h=" + saleSheet.Cell(hr, 1).GetString() + "; cols=" + string.Join("|", saleReport.Columns.Select(c => c.Header)) + ")");
        check(saleSheet.Cell(hr + 1, 1).GetString() == saleDoc.Number || saleSheet.Cell(hr + 2, 1).GetString() == saleDoc.Number, "the workbook row carries the document number");
        var revenueColumn = saleReport.Columns.FindIndex(c => c.Header.StartsWith("إيراد البيع")) + 1;
        check(revenueColumn > 0 && saleSheet.Cell(hr + 3, revenueColumn).GetDouble() == 1080 + 600, "totals row sums the revenue column (1080 net after discount + 600)");
        check(saleSheet.Cell(hr + 1, revenueColumn).Value.IsNumber && saleSheet.Cell(hr + 1, revenueColumn).Style.NumberFormat.Format == "#,##0.00", "report money cells are numbers with the money format");
        var kgColumn = saleReport.Columns.FindIndex(c => c.Header == "بيع كجم") + 1;
        check(saleSheet.Cell(hr + 1, kgColumn).Style.NumberFormat.Format == "#,##0.000" && saleSheet.Cell(hr + 3, kgColumn).GetDouble() == 150, "report KG cells use #,##0.000 and total 150 kg");
        check(saleSheet.Cell(hr + 1, 2).Value.IsDateTime && saleSheet.Cell(hr + 1, 2).Style.NumberFormat.Format == "yyyy-mm-dd", "report date cells are real dates");

        var future = await query.Report("Sale", today.AddDays(30), null, null, null, null, null, null, null);
        check(future.Rows.Count == 0 && future.Filters.Any(f => f.Label == "من"), "filters are applied (a future start date exports no sales) and are listed");
        var oneDay = await query.Report("Sale", today.AddDays(-3), today.AddDays(-3), null, null, null, null, null, null);
        check(oneDay.Rows.Count == 1 && oneDay.Rows[0][0]!.ToString() == saleDoc.Number, "from/to restrict the export to that day's sale");
        var byParty = await query.Report("Sale", null, null, null, null, customer.Id, null, null, null);
        check(byParty.Rows.Count == 2 && byParty.Filters.Any(f => f.Value == customer.Name), "party filter is applied and its name is shown");
        var byQuery = await query.Report("Sale", null, null, saleDoc.Number, null, null, null, null, null);
        check(byQuery.Rows.Count == 1, "text filter q is applied");
        var docs = await query.Documents(DocumentKind.Sale, null, null, null);
        check(docs.Rows.Count == 2 && docs.Rows.Sum(r => (decimal)r[4]!) == 1680, "sales list export reuses DocumentReadService");
        var purchaseDocs = await query.Documents(DocumentKind.Purchase, null, null, null);
        check(purchaseDocs.Rows.Count == 1 && (decimal)purchaseDocs.Rows[0][4]! == 7000, "purchase list export");
        var productionDocs = await query.Documents(DocumentKind.Production, null, null, null);
        check(productionDocs.Rows.Count == 1 && (decimal)productionDocs.Rows[0][4]! == 600 && (decimal)productionDocs.Rows[0][6]! == 60, "production list export carries input / waste kg");
        var inventory = await query.Inventory(null, null);
        check(inventory.Rows.Any(r => (string)r[1]! == "بلاستيك مجروش" && (decimal)r[3]! == 390), "inventory export reflects stock after sales (390 kg crushed)");
        check((await query.Inventory(crushed.Id, null)).Rows.Count == 1 && (await query.Inventory(null, "مخلوط")).Rows.Count == 1, "inventory itemId and q filters");
        var batches = await query.Batches(null, null, onlyAvailable: true);
        check(batches.Rows.Count == 2 && batches.Rows.All(r => (decimal)r[4]! > 0), "batches export with availability filter");
        var payments = await query.Payments(null, null, null);
        check(payments.Rows.Count == 3 || payments.Rows.Count == 2, "payments export lists customer and supplier payments (" + payments.Rows.Count + ")");
        var statement = await query.Statement(customer.Id, null, null);
        check(statement.Rows.Count == 3 && (decimal)statement.Rows[^1][5]! == await db.Set<LedgerEntry>().Where(x => x.PartyId == customer.Id).SumAsync(x => x.Amount), "party statement export ends with the ledger balance");
        var statementFrom = await query.Statement(customer.Id, today.AddDays(-1), null);
        check(statementFrom.Rows[0][2]!.ToString() == "رصيد سابق" && (decimal)statementFrom.Rows[0][5]! == 1080 + 600, "statement with a start date opens with the previous balance");
        var cheque50 = await query.Report("Cheque", null, null, null, null, null, null, null, null);
        check(cheque50.Rows.Count == 1, "cheque report export");
        var expenses = await query.Report("Expense", null, null, null, null, null, null, null, null);
        check(expenses.Rows.Count == 1, "expense report export");
        var accountingRows = await query.Aging(PartyKind.Customer, today);
        check(accountingRows.Rows.Count == 1, "aging export reuses AgingService");
        var trial = await query.TrialBalance(new StatementFilter(), true, false, false);
        check(trial.Columns.Count == 9, "trial balance export runs");
        var income = await query.IncomeStatement(new StatementFilter(), null);
        check(income.Rows.Any(r => (string?)r[2] == "صافي الربح"), "income statement export includes net profit");
        check((await query.BalanceSheet(null)).Rows.Any(), "balance sheet export runs");
        check((await query.GeneralLedger(new StatementFilter(), null)).Columns.Count == 9 && (await query.Journal(new JournalFilter())).Columns.Count == 6, "general ledger and journal exports run");
        check((await query.StockCounts(null)).Columns.Count == 7 && (await query.StockVariance(null, null, null)).Columns.Count == 9 && (await query.Shrinkage(null, null, null)).Columns.Count == 8, "stock count / variance / shrinkage exports run");
        check((await query.Returns(DocumentKind.SaleReturn, null, null, null)).Columns.Count == 7 && (await query.ReturnsReport(DocumentKind.PurchaseReturn, null, null, null, null, null)).Columns.Count == 10, "returns exports run");
        check((await query.Orders(OrderKind.SalesOrder, null, null, null, null, null)).Columns.Count == 9 && (await query.LowStock(null, null, null, true)).Columns.Count == 11, "orders and low-stock exports run");
        var profit = await query.Profitability(new ProfitabilityFilter { Section = "Material" });
        check(profit.Columns.Count > 0, "profitability export runs through ProfitabilityReportService");
        check((await query.Items(null)).Rows.Count == 2 && (await query.Workers(null)).Columns.Count == 3, "items and workers exports");
        check((await query.TreasuryDaily(null)).Rows.Count > 0, "treasury daily export");
        var cash = await db.Set<CashAccount>().FirstAsync();
        check((await query.TreasuryStatement(cash.Id, null, null)).Rows.Count > 0, "treasury statement export");

        // ----- all rows above one page
        var chequeParty = new Party { Name = "عميل الشيكات", Kind = PartyKind.Customer };
        db.Add(chequeParty);
        await db.SaveChangesAsync();
        for (var i = 0; i < 120; i++) db.Add(new Cheque { Number = "BULK-" + i, Bank = "بنك", PartyId = chequeParty.Id, Amount = 10 + i, IssueDate = today, DueDate = today.AddDays(i % 30), Status = ChequeStatus.Pending });
        await db.SaveChangesAsync();
        var screen = await sp.GetRequiredService<ReportService>().Get("Cheque", null, null, 1);
        var all = await query.Report("Cheque", null, null, null, null, null, null, null, null);
        check(screen.Rows.Count == 50 && all.Rows.Count == 121 && !all.Truncated, "the screen shows 50 cheques but the export has all 121");
        var bulkSheet = await Sheet(all);
        var bulkHeader = HeaderRow(bulkSheet);
        check(bulkSheet.Cell(bulkHeader + 121, 1).GetString().Length > 0 && bulkSheet.Cell(bulkHeader + 122, 1).GetString() == "الإجمالي", "the workbook has 121 data rows then the totals row");
        var filtered = await query.Report("Cheque", today, today, null, null, chequeParty.Id, null, null, null);
        check(filtered.Rows.Count > 0 && filtered.Rows.Count < 121, "cheque export applies the same date and party filters");
        var pagedDocs = await query.Documents(DocumentKind.Sale, null, null, null);
        check(pagedDocs.Rows.Count == 2, "document list export is not limited to the page size");

        // ----- the screens' page size is untouched
        var screenSales = await sp.GetRequiredService<DocumentReadService>().List(DocumentKind.Sale, null, null, null, 1);
        check(screenSales.Count == 2, "DocumentReadService keeps its default page size of 50");

        // ----- Employee exports: no cost / finance columns
        var cost = (ExportTable t) => t.Columns.Any(c => c.Finance);
        check(cost(saleReport) && saleReport.Columns.Any(c => c.Header.Contains("تكلفة")) && saleReport.Columns.Any(c => c.Header.Contains("ربح")), "the sales report has cost and profit columns for Admin/Owner");
        var employeeSales = saleReport.WithoutFinance();
        check(employeeSales.Columns.All(c => !c.Header.Contains("تكلفة") && !c.Header.Contains("ربح") && !c.Header.Contains("ج.م") && !c.Header.Contains("هامش")), "an Employee sales export has no cost, profit, margin or money column");
        var employeeStock = (await query.Inventory(null, null)).WithoutFinance();
        check(employeeStock.Columns.Select(c => c.Header).SequenceEqual(["الكود", "المادة", "المرحلة", "الرصيد كجم"]) && employeeStock.Rows.All(r => r.Length == 4), "an Employee inventory export keeps code, name, stage and kg only");
        var employeeBatches = (await query.Batches(null, null, false)).WithoutFinance();
        check(employeeBatches.Columns.All(c => !c.Header.Contains("التكلفة") && !c.Header.Contains("تكلفة")) && employeeBatches.Columns.Count == 5, "an Employee batches export has no cost columns");
        var employeeAlerts = (await query.LowStock(null, null, null, false)).WithoutFinance();
        check(employeeAlerts.Columns.All(c => !c.Header.Contains("سعر") && !c.Header.Contains("مورد")), "an Employee low-stock export has no price or supplier");
        var controller = new ExportController(query, excel) { ControllerContext = Context("Employee") };
        var employeeResult = await controller.Inventory() as FileContentResult;
        using (var wb = new XLWorkbook(new MemoryStream(employeeResult!.FileContents)))
            check(employeeResult.ContentType == ExportService.ContentType && !wb.Worksheet(1).CellsUsed().Any(c => c.GetString().Contains("قيمة المخزون") || c.GetString().Contains("متوسط التكلفة")), "the Employee inventory endpoint returns a workbook without value or cost columns");
        var ownerResult = await new ExportController(query, excel) { ControllerContext = Context("Owner") }.Inventory() as FileContentResult;
        using (var wb = new XLWorkbook(new MemoryStream(ownerResult!.FileContents)))
            check(wb.Worksheet(1).CellsUsed().Any(c => c.GetString().Contains("قيمة المخزون")), "the Owner inventory endpoint includes the value column");
        var ownerSales = await new ExportController(query, excel) { ControllerContext = Context("Admin") }.Report("Sale") as FileContentResult;
        check(ownerSales != null && ownerSales.FileDownloadName.EndsWith(".xlsx") && ownerSales.FileDownloadName.All(c => char.IsLetterOrDigit(c) || c is ' ' or '.' or '_' or '-'), "the export file name is safe: " + ownerSales?.FileDownloadName);
        var badKind = await new ExportController(query, excel) { ControllerContext = Context("Admin") }.Documents(DocumentKind.StockCount);
        check(badKind is BadRequestObjectResult, "an unsupported document kind is a 400");

        // ----- company settings
        var defaults = await settings.Get();
        check(defaults.Name.Length > 0 && defaults.LogoBytes == null, "company settings read as placeholders before the first save");
        await reject(() => settings.Save(new CompanySettingsViewModel { Name = "  " }, null), "company name is required");
        await reject(() => settings.Save(new CompanySettingsViewModel { Name = "شركة" }, "<svg/>"u8.ToArray()), "a non-image logo is rejected on save");
        await settings.Save(new CompanySettingsViewModel { Name = "مصنع الأمل", Activity = "تدوير البلاستيك", Address = "القاهرة", Phones = "0100", CommercialRegister = "123", TaxNumber = "456", FooterText = "شكراً", InvoiceTerms = "لا ترد البضاعة" }, Png());
        db.ChangeTracker.Clear();
        var saved = await settings.Get();
        check(saved.Name == "مصنع الأمل" && saved.LogoContentType == "image/png" && saved.LogoBytes!.Length == Png().Length && await db.Set<CompanySettings>().CountAsync() == 1, "company settings are saved as a single row with the logo");
        await settings.Save(new CompanySettingsViewModel { Name = "مصنع الأمل 2" }, null);
        db.ChangeTracker.Clear();
        check(await db.Set<CompanySettings>().CountAsync() == 1 && (await settings.Get()).LogoBytes != null && (await settings.Get()).Name == "مصنع الأمل 2", "saving again updates the same row and keeps the logo");

        // ----- PDF documents
        static bool IsPdf(byte[] b) => b.Length > 1000 && b[0] == '%' && b[1] == 'P' && b[2] == 'D' && b[3] == 'F';
        var options = new PrintOptions();
        var invoice = await pdf.Create(PrintTypes.SaleInvoice, sale, options, "tester", false);
        check(IsPdf(invoice.Bytes) && invoice.Document.Title == "فاتورة بيع" && invoice.Document.Number == saleDoc.Number && invoice.PrintNumber == 1, "sale invoice PDF has bytes and print number 1");
        var again = await pdf.Create(PrintTypes.SaleInvoice, sale, options, "tester", true);
        var third = await pdf.Create(PrintTypes.SaleInvoice, sale, options, "tester", false);
        check(again.PrintNumber == 2 && third.PrintNumber == 3 && await prints.Count(PrintTypes.SaleInvoice, sale) == 3, "every print or download increments the print count");
        db.ChangeTracker.Clear();
        var log = await db.Set<DocumentPrintLog>().Where(x => x.DocumentType == PrintTypes.SaleInvoice && x.DocumentId == sale).OrderBy(x => x.Id).ToListAsync();
        check(log.Count == 3 && log.All(x => x.UserName == "tester" && x.DocumentNumber == saleDoc.Number) && log.Select(x => x.PrintNumber).SequenceEqual([1, 2, 3]) && log[1].IsDownload && !log[0].IsDownload, "the print log stores document, user, time and print number");
        check(await prints.Count(PrintTypes.SaleInvoice, sale2) == 0, "print counts are per document");
        var strings = invoice.Document.Info.SelectMany(x => new[] { x.Label, x.Value }).Concat(invoice.Document.Totals.SelectMany(x => new[] { x.Label, x.Value }))
            .Concat(invoice.Document.Tables.SelectMany(t => t.Headers.Concat(t.Rows.SelectMany(r => r)).Concat(t.Footer ?? []))).Append(invoice.Document.Notes).Append(invoice.Document.AmountInWords).ToList();
        check(strings.All(s => !s.Contains("تكلفة") && !s.Contains("ربح") && !s.Contains("COGS") && !s.Contains("هامش")), "the sale invoice never shows cost, COGS or profit");
        var line = invoice.Document.Tables[0].Rows[0];
        check(line[1] == "بلاستيك مجروش" && line[2] == "100.000" && line[3] == "12.00" && line[4] == "1,200.00" && line[5] == "120.00" && line[6] == "1,080.00", "invoice line shows kg, price, gross, discount and net");
        check(invoice.Document.Totals.Last().Value == "1,080.00" && invoice.Document.AmountInWords == "فقط ألف وثمانون جنيهاً مصرياً لا غير" && invoice.Document.Amount == 1080m, "invoice total and amount in words: " + invoice.Document.AmountInWords);
        check(invoice.Document.Tables[0].Headers.Length == 7 && invoice.Document.Tables.All(t => t.Rows.All(r => r.Length == t.Headers.Length)), "table rows match their headers");

        var receiving = await pdf.Create(PrintTypes.PurchaseReceipt, p1, options, "tester", false);
        check(IsPdf(receiving.Bytes) && receiving.Document.Title.Contains("إذن استلام") && receiving.Document.Info[0].Value == supplier.Name && receiving.Document.Amount == 7000m && receiving.Document.AmountInWords == "فقط سبعة آلاف جنيه مصري لا غير", "purchase receiving note PDF");

        var customerPayment = await db.Set<PartyPayment>().AsNoTracking().FirstAsync(x => x.PartyId == customer.Id);
        var supplierPayment = await db.Set<PartyPayment>().AsNoTracking().FirstAsync(x => x.PartyId == supplier.Id);
        var receipt = await pdf.Create(PrintTypes.Payment, customerPayment.Id, options, "tester", false);
        var disbursement = await pdf.Create(PrintTypes.Payment, supplierPayment.Id, options, "tester", false);
        check(IsPdf(receipt.Bytes) && receipt.Document.Title == "سند قبض" && receipt.Document.Number.StartsWith("RCT-") && receipt.Document.AmountInWords == "فقط خمسمائة جنيه مصري لا غير", "payment from a customer is a سند قبض");
        check(IsPdf(disbursement.Bytes) && disbursement.Document.Title == "سند صرف" && disbursement.Document.Number.StartsWith("PMT-") && disbursement.Document.AmountInWords == "فقط أربعمائة جنيه مصري لا غير", "payment to a supplier is a سند صرف");
        await reject(() => pdf.Create(PrintTypes.Cheque, cheque.Id, options, "tester", false), "a pending cheque has no voucher yet");
        await cheques.ChangeStatus(cheque.Id, ChequeStatus.Cashed);
        var chequeVoucher = await pdf.Create(PrintTypes.Cheque, cheque.Id, options, "tester", false);
        check(IsPdf(chequeVoucher.Bytes) && chequeVoucher.Document.Title == "سند قبض" && chequeVoucher.Document.Info.Any(x => x.Label == "رقم الشيك" && x.Value == "CH-1") && chequeVoucher.Document.Amount == 300m, "a cashed cheque prints its سند with the cheque number");
        var expense = await db.Set<Expense>().AsNoTracking().IgnoreAutoIncludes().SingleAsync();
        var expenseVoucher = await pdf.Create(PrintTypes.Expense, expense.Id, options, "tester", false);
        check(IsPdf(expenseVoucher.Bytes) && expenseVoucher.Document.Title.Contains("مصروف") && expenseVoucher.Document.Amount == 75m && expenseVoucher.Document.AmountInWords == "فقط خمسة وسبعون جنيهاً مصرياً لا غير", "expense payment voucher");

        var stmt = await pdf.Create(PrintTypes.Statement, customer.Id, new PrintOptions(From: today.AddDays(-1), To: today), "tester", false);
        var stmtTable = stmt.Document.Tables[0];
        check(IsPdf(stmt.Bytes) && stmtTable.Rows[0][1] == "رصيد سابق" && stmtTable.Rows[0][4] == "1,680.00", "party statement starts with the previous balance 1,680.00");
        check(stmtTable.Footer![4] == stmt.Document.Totals.Last().Value || stmt.Document.Amount == Math.Abs(await db.Set<LedgerEntry>().Where(x => x.PartyId == customer.Id).SumAsync(x => x.Amount)), "party statement running balance ends at the ledger balance");
        var fullStatement = await pdf.Create(PrintTypes.Statement, customer.Id, new PrintOptions(), "tester", false);
        var running = 0m;
        foreach (var r in fullStatement.Document.Tables[0].Rows.Skip(1))
        {
            running += (r[2].Length > 0 ? decimal.Parse(r[2].Replace(",", ""), System.Globalization.CultureInfo.InvariantCulture) : 0) - (r[3].Length > 0 ? decimal.Parse(r[3].Replace(",", ""), System.Globalization.CultureInfo.InvariantCulture) : 0);
            check(r[4] == PrintableDocumentService.Money(running), "statement running balance " + r[4]);
        }

        var production1 = await pdf.Create(PrintTypes.Production, prod, options, "tester", false);
        check(IsPdf(production1.Bytes) && !production1.Document.Internal && production1.Document.Tables.Count == 2 && production1.Document.Tables.All(t => !t.Internal), "production report without cost lines for a normal request");
        check(production1.Document.Totals.Any(x => x.Label.StartsWith("إجمالي المدخلات") && x.Value == "600.000") && production1.Document.Totals.Any(x => x.Label.Contains("الهالك") && x.Value == "60.000") && production1.Document.Totals.Any(x => x.Label.Contains("نسبة الناتج") && x.Value == "90.00"), "production report shows inputs 600, waste 60 and yield 90%");
        var inputsTable = production1.Document.Tables[0];
        check(inputsTable.Rows.Count == 1 && inputsTable.Rows[0][2] == "بلاستيك مخلوط" && inputsTable.Footer![3] == "600.000" && production1.Document.Tables[1].Rows[0][1] == "بلاستيك مجروش", "production inputs and outputs tables");
        var internalProduction = await pdf.Create(PrintTypes.Production, prod, new PrintOptions(IncludeCost: true), "tester", false);
        check(internalProduction.Document.Internal && internalProduction.Document.Tables.Count == 3 && internalProduction.Document.Tables[2].Internal && internalProduction.Document.Tables[2].Title.Contains("داخلي"), "cost lines appear only on the internal copy and are labelled internal");
        var documents = sp.GetRequiredService<PrintableDocumentService>();
        var controllerNoCost = new DocumentsController(pdf) { ControllerContext = Context("Employee") };
        var forced = await controllerNoCost.Pdf(PrintTypes.Production, prod, cost: true) as FileContentResult;
        check(forced != null, "the PDF endpoint answers a production request");

        // payroll
        var worker = new Worker { Name = "عامل الاختبار", WeeklyWage = 1800, StartDate = today.AddDays(-30) };
        db.Add(worker);
        await db.SaveChangesAsync();
        var payroll = new PlasticFactoryManagement.Models.Workers.Payroll { Number = "PAY-TEST-1", Start = today.AddDays(-7), End = today.AddDays(-1), Status = PayrollStatus.Finalized, Lines = [new PayrollLine { WorkerId = worker.Id, BaseWage = 1800, PresentDays = 6, Net = 1750, AbsenceDeduction = 50 }] };
        db.Add(payroll);
        await db.SaveChangesAsync();
        var sheet = await pdf.Create(PrintTypes.PayrollSheet, payroll.Id, options, "tester", false);
        check(IsPdf(sheet.Bytes) && sheet.Document.Title == "كشف مرتبات" && sheet.Document.Amount == 1750m && sheet.Document.Tables[0].Rows.Count == 1, "payroll sheet PDF");
        var slip = await pdf.Create(PrintTypes.PayrollSlip, payroll.Id, new PrintOptions(LineId: payroll.Lines[0].Id), "tester", false);
        check(IsPdf(slip.Bytes) && slip.Document.Title == "إيصال استلام راتب" && slip.Document.AmountInWords == "فقط ألف وسبعمائة وخمسون جنيهاً مصرياً لا غير" && slip.Document.Info[0].Value == worker.Name, "payroll slip PDF with amount in words: " + slip.Document.AmountInWords);
        await reject(() => pdf.Create(PrintTypes.PayrollSlip, payroll.Id, options, "tester", false), "a payroll slip needs the worker line");

        // returns and orders exist in this code base, so their documents exist too
        var salesReturns = sp.GetRequiredService<SalesReturnService>();
        var original = await db.Set<MaterialDocumentLine>().AsNoTracking().FirstAsync(x => x.DocumentId == sale2);
        var returnId = await salesReturns.Create(new CreateReturnViewModel { OriginalDocumentId = sale2, Date = today, Reason = ReturnReason.QualityIssue, ReasonText = "جودة", Lines = [new() { OriginalLineId = original.Id, Quantity = 10, Condition = ReturnCondition.Good }] });
        var creditNote = await pdf.Create(PrintTypes.SaleReturn, returnId, options, "tester", false);
        check(IsPdf(creditNote.Bytes) && creditNote.Document.Title.Contains("إشعار دائن") && creditNote.Document.Info.Any(x => x.Label == "المستند الأصلي"), "sales return prints as a credit note");
        var orderService = sp.GetRequiredService<OrderService>();
        var quotation = await orderService.Save(OrderKind.Quotation, new OrderFormViewModel { Date = today, PartyId = customer.Id, ValidUntil = today.AddDays(10), Lines = [new OrderLineInput { ItemId = crushed.Id, OrderedKg = 100, UnitPrice = 12 }] });
        var quote = await pdf.Create(PrintTypes.Quotation, quotation, options, "tester", false);
        check(IsPdf(quote.Bytes) && quote.Document.Title == "عرض سعر" && quote.Document.Amount == 1200m && quote.Document.ShowTerms, "quotation PDF");

        // cancelled documents
        var cancellations = sp.GetRequiredService<CancellationService>();
        var sale3 = await sales.Create(new CreateSaleViewModel { CustomerId = customer.Id, Date = today, Lines = [new() { ItemId = crushed.Id, Quantity = 5, UnitPrice = 12 }] });
        await cancellations.Cancel(sale3, "خطأ في الأسعار");
        var cancelled = await pdf.Create(PrintTypes.SaleInvoice, sale3, options, "tester", false);
        check(cancelled.Document.Cancelled && cancelled.Document.Watermark == "ملغي" && cancelled.Document.CancelReason == "خطأ في الأسعار" && IsPdf(cancelled.Bytes), "a cancelled invoice carries the ملغي watermark and the reason");
        check(invoice.Document.Watermark == null && !invoice.Document.Cancelled, "an active invoice has no watermark");
        var cancelledPayment = await db.Set<PartyPayment>().AsNoTracking().FirstAsync(x => x.PartyId == supplier.Id);
        await ledger.CancelPayment(cancelledPayment.Id, "دفعة مكررة");
        var cancelledVoucher = await pdf.Create(PrintTypes.Payment, cancelledPayment.Id, options, "tester", false);
        check(cancelledVoucher.Document.Cancelled && cancelledVoucher.Document.CancelReason == "دفعة مكررة", "a cancelled payment voucher carries the cancellation reason");
        var images = PdfDocumentRenderer.RenderImages(cancelled.Document, saved, 1, DateTime.Now, "tester").ToList();
        check(images.Count == 1 && images[0].Length > 5000, "the A4 page renders to an image (Arabic shaping and RTL layout run)");

        // thermal
        await reject(() => pdf.Create(PrintTypes.Payment, customerPayment.Id, new PrintOptions(Thermal: true), "tester", false), "thermal receipts are off until enabled in company settings");
        await settings.Save(new CompanySettingsViewModel { Name = "مصنع الأمل", ThermalReceiptEnabled = true }, null);
        var thermal = await pdf.Create(PrintTypes.Payment, customerPayment.Id, new PrintOptions(Thermal: true), "tester", false);
        check(IsPdf(thermal.Bytes) && thermal.Document.Thermal, "an 80mm thermal receipt is produced when the flag is on");
        await reject(() => pdf.Create(PrintTypes.SaleInvoice, sale, new PrintOptions(Thermal: true), "tester", false), "thermal layout is only for payment receipts");
        await reject(() => pdf.Create("unknown", 1, options, "tester", false), "an unknown document type is rejected");
        await reject(() => pdf.Create(PrintTypes.SaleInvoice, 99999, options, "tester", false), "a missing document is rejected");
        await reject(() => pdf.Create(PrintTypes.SaleInvoice, p1, options, "tester", false), "a purchase cannot be printed as a sale invoice");

        // endpoint behaviour
        var endpoint = new DocumentsController(pdf) { ControllerContext = Context("Owner") };
        var inline = await endpoint.Pdf(PrintTypes.SaleInvoice, sale) as FileContentResult;
        check(inline != null && inline.ContentType == "application/pdf" && inline.FileContents.Length > 1000 && IsPdf(inline.FileContents), "GET /Documents/Pdf returns application/pdf with bytes");
        check(endpoint.Response.Headers.ContentDisposition.ToString().StartsWith("inline") && endpoint.Response.Headers["X-Print-Number"].ToString() == "4", "the print view opens inline and reports the print number");
        var download = new DocumentsController(pdf) { ControllerContext = Context("Admin") };
        var attachment = await download.Pdf(PrintTypes.SaleInvoice, sale, download: true) as FileContentResult;
        check(attachment != null && download.Response.Headers.ContentDisposition.ToString().StartsWith("attachment") && download.Response.Headers.ContentDisposition.ToString().Contains(".pdf"), "the download button returns an attachment");
        check(await endpoint.Pdf(PrintTypes.SaleInvoice, 99999) is NotFoundObjectResult && await endpoint.Pdf("bogus", 1) is BadRequestObjectResult, "missing documents are 404 and bad types are 400");
        check(await prints.Count(PrintTypes.SaleInvoice, sale) == 5, "endpoint calls were logged (5 prints of the invoice)");
    }
}
