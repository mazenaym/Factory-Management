using PlasticFactoryManagement.Helpers;
using PlasticFactoryManagement.ViewModels.Dashboard;

namespace PlasticFactoryManagement.ViewModels.Navigation;

public sealed record HubKpi(string Label, decimal Value, string Unit);

/// <summary>TASK-061 module hub: the module's screens (already filtered by permission) plus optional figures.</summary>
public class ModuleHubViewModel
{
    public required NavigationConfig.NavModule Module { get; init; }
    public bool Finance { get; init; }
    public DateOnly From { get; set; }
    public Dictionary<string, int> Badges { get; } = [];
    public List<HubKpi> Kpis { get; set; } = [];
    public List<RecentActivityViewModel> Recent { get; set; } = [];
    public bool ShowRecent { get; set; }
    public int? Badge(NavigationConfig.NavChild child) => child.BadgeSource != null && Badges.TryGetValue(child.BadgeSource, out var n) && n > 0 ? n : null;
}
