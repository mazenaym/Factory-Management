using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;
using PlasticFactoryManagement.Models;
using PlasticFactoryManagement.Services;
using PlasticFactoryManagement.ViewModels;

namespace PlasticFactoryManagement.Controllers;
public class HomeController(WorkbenchReadService workbench) : Controller
{
    public async Task<IActionResult> Index(DateOnly? from, DateOnly? to)
    {
        if (!User.IsInRole("Admin") && !User.IsInRole("Owner"))
            return RedirectToAction("Index", "Inventory");
        var today = BusinessClock.Today;
        return View(await workbench.Daily(from ?? today, to ?? today));
    }

    [AllowAnonymous]
    public IActionResult Error() => View(new ErrorViewModel { RequestId = HttpContext.TraceIdentifier });
}
