using Microsoft.AspNetCore.Mvc;
using PlasticFactoryManagement.Helpers;
using PlasticFactoryManagement.Services;
using PlasticFactoryManagement.ViewModels.Navigation;

namespace PlasticFactoryManagement.Controllers;

/// <summary>
/// TASK-061: module hub pages (/production, /sales, ...). Read-only: every figure comes from the services the
/// dashboard already uses; no new endpoint or query is introduced.
/// </summary>
public class ModulesController(WorkbenchReadService workbench, StockAlertService alerts, OrderReadService orders) : Controller
{
    public async Task<IActionResult> Hub(string key)
    {
        var config = NavigationConfig.Find(key);
        if (config == null) return NotFound();
        // An old list URL with filters (/Sales?q=..., /Inventory?itemId=5) now lands here: forward it to the list.
        if (Request.QueryString.HasValue && config.LegacyIndex != null) return Redirect(config.LegacyIndex + Request.QueryString);
        var finance = User.IsInRole("Admin") || User.IsInRole("Owner");
        var module = NavigationConfig.For(finance).FirstOrDefault(m => m.Key == config.Key);
        if (module == null) return Forbid();

        var model = new ModuleHubViewModel { Module = module, Finance = finance };
        var sources = module.Children.Select(c => c.BadgeSource).OfType<string>().ToHashSet();
        if (sources.Contains("lowStock")) model.Badges["lowStock"] = await alerts.LowCount();
        if (finance && sources.Overlaps(["lateDeliveries", "expiringQuotations", "openPurchaseOrders"]))
        {
            var o = await orders.Dashboard();
            model.Badges["lateDeliveries"] = o.LateDeliveries;
            model.Badges["expiringQuotations"] = o.ExpiringQuotations;
            model.Badges["openPurchaseOrders"] = o.OpenPurchaseOrders;
        }

        if (finance && Kpis.TryGetValue(module.Key, out var keys))
        {
            var today = BusinessClock.Today;
            model.From = new DateOnly(today.Year, today.Month, 1);
            var daily = await workbench.Daily(model.From, today);
            model.Kpis = keys.Where(daily.Metrics.ContainsKey).Select(k => new HubKpi(k, daily.Metrics[k], Unit(k))).ToList();
            model.Recent = daily.Recent.Select(r => (Activity: r, Path: Canonical(r.Url)))
                .Where(x => NavigationConfig.Locate([module], x.Path).Module != null)
                .Select(x => { x.Activity.Url = x.Path; return x.Activity; }).ToList();
            model.ShowRecent = RecentModules.Contains(module.Key);
        }
        ViewData["Title"] = module.Label;
        return View(model);
    }

    /// <summary>Per-module KPI keys, read from <see cref="DashboardService"/> metrics for the current month.</summary>
    private static readonly Dictionary<string, string[]> Kpis = new()
    {
        ["production"] = ["مدخلات التصنيع والفرز كجم", "الناتج الجيد كجم", "نسبة الناتج الجيد %", "تكاليف التشغيل"],
        ["inventory"] = ["المخزون الحالي كجم", "هالك قابل للبيع كجم"],
        ["sales"] = ["قيمة المبيعات", "بيع كجم", "التحصيلات", "مستحق على العملاء"],
        ["purchases"] = ["قيمة المشتريات", "شراء كجم", "مستحق للموردين"],
        ["treasury"] = ["التحصيلات", "المصروفات"],
        ["accounts"] = ["مستحق على العملاء", "مستحق للموردين", "المصروفات"],
        ["workers"] = ["صافي أجور الفترة", "السلف المتبقية"],
        ["reports"] = ["قيمة المبيعات", "قيمة المشتريات", "المصروفات", "تكاليف التشغيل"],
    };

    /// <summary>Modules whose documents appear in the dashboard's recent-activity feed.</summary>
    private static readonly HashSet<string> RecentModules = ["production", "sales", "purchases", "accounts", "inventory"];

    private static string Unit(string key) => key.Contains("كجم") ? "كجم" : key.Contains('%') ? "%" : "ج.م";

    /// <summary>Rewrites an old <c>/Controller/Action/id?query</c> link to its module URL.</summary>
    private string Canonical(string url)
    {
        var parts = url.Split('?', 2);
        var segments = parts[0].Trim('/').Split('/');
        if (segments.Length == 0 || !NavigationConfig.MountedControllers.Contains(segments[0])) return url;
        var path = Url.Action(segments.Length > 1 ? segments[1] : "Index", segments[0], new { id = segments.Length > 2 ? segments[2] : null });
        return path == null ? url : path + (parts.Length > 1 ? "?" + parts[1] : "");
    }
}
