using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PlasticFactoryManagement.Services;

namespace PlasticFactoryManagement.Controllers;

[Authorize(Policy = "Finance")]
public class AccountsController(WorkbenchReadService workbench) : Controller
{
    public async Task<IActionResult> Index(string tab = "customers", string? q = null, int page = 1) => View(await workbench.Accounts(tab, q, page));
}
