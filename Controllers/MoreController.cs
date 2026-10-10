using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace PlasticFactoryManagement.Controllers;

[Authorize(Policy = "Finance")]
public class MoreController : Controller
{
    public IActionResult Index() => View();
}
