using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Routing;

namespace PlasticFactoryManagement.Helpers;

/// <summary>
/// TASK-061: turns <see cref="NavigationConfig"/> into routes. Module hubs live at <c>/{module}</c> and every module
/// controller under its module (<c>/sales/invoices/...</c>). The old <c>/{controller}/{action}/{id?}</c> route stays
/// registered so posts from cached pages keep working; GET requests that reach a module controller through it are
/// redirected to the new URL, query string preserved, so no bookmark or hard-coded link breaks.
/// </summary>
public static class NavigationRouting
{
    public const string LegacyRouteName = "default";

    public static void MapNavigationRoutes(this WebApplication app)
    {
        foreach (var module in NavigationConfig.Modules)
            app.MapControllerRoute("hub-" + module.Key, module.Key, new { controller = "Modules", action = "Hub", key = module.Key }).WithStaticAssets();
        // Single-action mounts first so link generation picks them before the controller's catch-all.
        var i = 0;
        foreach (var mount in NavigationConfig.Mounts.OrderBy(m => m.Action == null ? 1 : 0))
        {
            var name = $"nav-{i++}-{mount.Controller}";
            if (mount.Action != null) app.MapControllerRoute(name, mount.Template, new { controller = mount.Controller, action = mount.Action }).WithStaticAssets();
            else app.MapControllerRoute(name, mount.Template + "/{action=Index}/{id?}", new { controller = mount.Controller }).WithStaticAssets();
        }
        app.MapControllerRoute(LegacyRouteName, "{controller=Home}/{action=Index}/{id?}").WithStaticAssets();
    }

    /// <summary>Must run after UseRouting (it reads the selected endpoint).</summary>
    public static IApplicationBuilder UseLegacyNavigationRedirects(this IApplicationBuilder app) => app.Use(async (context, next) =>
    {
        var request = context.Request;
        if ((HttpMethods.IsGet(request.Method) || HttpMethods.IsHead(request.Method))
            && context.GetEndpoint() is RouteEndpoint endpoint
            && endpoint.RoutePattern.Parameters.Any(p => p.Name == "controller") // matched the legacy {controller}/{action} route
            && endpoint.Metadata.GetMetadata<ControllerActionDescriptor>() is { } action
            && NavigationConfig.MountedControllers.Contains(action.ControllerName))
        {
            var links = context.RequestServices.GetRequiredService<LinkGenerator>();
            var values = new RouteValueDictionary();
            if (request.RouteValues.TryGetValue("id", out var id) && id != null) values["id"] = id;
            var target = links.GetPathByAction(action.ActionName, action.ControllerName, values);
            if (target != null && !string.Equals(NavigationConfig.Normalize(target), NavigationConfig.Normalize(request.Path), StringComparison.OrdinalIgnoreCase))
            {
                context.Response.Redirect(target + request.QueryString, permanent: true);
                return;
            }
        }
        await next();
    });
}
