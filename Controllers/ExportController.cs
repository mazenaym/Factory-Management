using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PlasticFactoryManagement.Services;

namespace PlasticFactoryManagement.Controllers;
// TASK-058: "تصدير Excel". Every action is a GET with the SAME parameters as the screen it exports (minus paging) and the SAME authorization
// as that screen: Finance (Admin / Owner) everywhere except the three screens Employees can open (stock, batches, low-stock alerts),
// where cost / price columns are dropped for non-finance users exactly like the screen.
[Authorize]
public class ExportController(ExportQueryService query, ExportService excel) : Controller
{
    private bool Finance => User.IsInRole("Admin") || User.IsInRole("Owner");

    private async Task<IActionResult> Send(Func<Task<ExportTable>> build, bool finance = true)
    {
        try
        {
            var table = await build();
            if (!finance) table = table.WithoutFinance();
            if (table.Truncated) Response.Headers["X-Export-Truncated"] = "true";
            return File(excel.Build(table), ExportService.ContentType, PrintFileName.Make(table.Title.Length > 60 ? table.Title[..60] : table.Title, BusinessClock.Now.ToString("yyyyMMdd-HHmm"), "xlsx"));
        }
        catch (BusinessException e)
        {
            TempData["Error"] = e.Message;
            var back = Request.Headers.Referer.ToString();
            return Uri.TryCreate(back, UriKind.Absolute, out var uri) && uri.Host == Request.Host.Host ? Redirect(uri.PathAndQuery) : BadRequest(e.Message);
        }
    }

    // ----- Finance screens -----
    [Authorize(Policy = "Finance")]
    public Task<IActionResult> Report(string type = "Inventory", DateOnly? from = null, DateOnly? to = null, string? q = null, int? itemId = null, int? partyId = null, int? workerId = null, int? categoryId = null, string? status = null, string? month = null)
    {
        // The associations screen filters by month (yyyy-MM) instead of from / to.
        if (type == "Association" && from == null && to == null && DateOnly.TryParseExact(month + "-01", "yyyy-MM-dd", out var first)) (from, to) = (first, first.AddMonths(1).AddDays(-1));
        return Send(() => query.Report(type, from, to, q, itemId, partyId, workerId, categoryId, status));
    }

    [Authorize(Policy = "Finance")]
    public Task<IActionResult> Profitability(ProfitabilityFilter filter) => Send(() => query.Profitability(filter));

    [Authorize(Policy = "Finance")]
    public Task<IActionResult> Documents(DocumentKind kind, DateOnly? from = null, DateOnly? to = null, string? q = null) =>
        kind is DocumentKind.Purchase or DocumentKind.Sale or DocumentKind.Sorting or DocumentKind.Production ? Send(() => query.Documents(kind, from, to, q)) : Task.FromResult<IActionResult>(BadRequest("نوع المستند غير مدعوم للتصدير"));

    [Authorize(Policy = "Finance")]
    public Task<IActionResult> Payments(int? partyId = null, DateOnly? from = null, DateOnly? to = null) => Send(() => query.Payments(partyId, from, to));

    [Authorize(Policy = "Finance")]
    public Task<IActionResult> Statement(int id, DateOnly? from = null, DateOnly? to = null) => Send(() => query.Statement(id, from, to));

    [Authorize(Policy = "Finance")]
    public Task<IActionResult> Items(string? q = null) => Send(() => query.Items(q));

    [Authorize(Policy = "Finance")]
    public Task<IActionResult> Workers(string? q = null) => Send(() => query.Workers(q));

    [Authorize(Policy = "Finance")]
    public Task<IActionResult> TreasuryStatement(int id, DateOnly? from = null, DateOnly? to = null) => Send(() => query.TreasuryStatement(id, from, to));

    [Authorize(Policy = "Finance")]
    public Task<IActionResult> TreasuryDaily(DateOnly? date = null) => Send(() => query.TreasuryDaily(date));

    [Authorize(Policy = "Finance")]
    public Task<IActionResult> TreasuryMovements(MovementFilter filter) => Send(() => query.TreasuryMovements(filter));

    [Authorize(Policy = "Finance")]
    public Task<IActionResult> Journal(JournalFilter filter) => Send(() => query.Journal(filter));

    [Authorize(Policy = "Finance")]
    public Task<IActionResult> AccountLedger(int? accountId = null, DateOnly? from = null, DateOnly? to = null) => Send(() => query.AccountLedger(accountId, from, to));

    [Authorize(Policy = "Finance")]
    public Task<IActionResult> TrialBalance(StatementFilter filter, bool hideZero = true, bool leafOnly = false, bool excludeClosing = false) => Send(() => query.TrialBalance(filter, hideZero, leafOnly, excludeClosing));

    [Authorize(Policy = "Finance")]
    public Task<IActionResult> IncomeStatement(StatementFilter filter, string? compare = null) => Send(() => query.IncomeStatement(filter, compare));

    [Authorize(Policy = "Finance")]
    public Task<IActionResult> BalanceSheet(DateOnly? asOf = null) => Send(() => query.BalanceSheet(asOf));

    [Authorize(Policy = "Finance")]
    public Task<IActionResult> GeneralLedger(StatementFilter filter, string? prefix = null) => Send(() => query.GeneralLedger(filter, prefix));

    [Authorize(Policy = "Finance")]
    public Task<IActionResult> Aging(PartyKind kind = PartyKind.Customer, DateOnly? asOf = null) => Send(() => query.Aging(kind, asOf));

    [Authorize(Policy = "Finance")]
    public Task<IActionResult> StockCounts(StockCountStatus? status = null) => Send(() => query.StockCounts(status));

    [Authorize(Policy = "Finance")]
    public Task<IActionResult> StockVariance(DateOnly? from = null, DateOnly? to = null, int? itemId = null) => Send(() => query.StockVariance(from, to, itemId));

    [Authorize(Policy = "Finance")]
    public Task<IActionResult> Shrinkage(DateOnly? from = null, DateOnly? to = null, AdjustmentReason? reason = null) => Send(() => query.Shrinkage(from, to, reason));

    [Authorize(Policy = "Finance")]
    public Task<IActionResult> Returns(DocumentKind kind = DocumentKind.SaleReturn, string? q = null, DateOnly? from = null, DateOnly? to = null) =>
        kind is DocumentKind.SaleReturn or DocumentKind.PurchaseReturn ? Send(() => query.Returns(kind, q, from, to)) : Task.FromResult<IActionResult>(BadRequest("نوع المرتجع غير مدعوم"));

    [Authorize(Policy = "Finance")]
    public Task<IActionResult> ReturnsReport(DocumentKind kind = DocumentKind.SaleReturn, DateOnly? from = null, DateOnly? to = null, int? partyId = null, int? itemId = null, ReturnReason? reason = null) =>
        kind is DocumentKind.SaleReturn or DocumentKind.PurchaseReturn ? Send(() => query.ReturnsReport(kind, from, to, partyId, itemId, reason)) : Task.FromResult<IActionResult>(BadRequest("نوع المرتجع غير مدعوم"));

    [Authorize(Policy = "Finance")]
    public Task<IActionResult> Orders(OrderKind kind = OrderKind.SalesOrder, OrderStatus? status = null, string? q = null, DateOnly? from = null, DateOnly? to = null, string? view = null) =>
        Send(() => query.Orders(kind, status, q, from, to, view));

    // ----- screens Employees can open: finance columns removed for them -----
    public Task<IActionResult> Inventory(int? itemId = null, string? q = null) => Send(() => query.Inventory(itemId, q), Finance);

    public Task<IActionResult> Batches(int? itemId = null, string? q = null, bool onlyAvailable = false) => Send(() => query.Batches(itemId, q, onlyAvailable), Finance);

    public Task<IActionResult> LowStock(string? q = null, MaterialStage? stage = null, string? category = null) => Send(() => query.LowStock(q, stage, category, Finance), Finance);
}
