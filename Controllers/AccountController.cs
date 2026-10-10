using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using PlasticFactoryManagement.Models;
using PlasticFactoryManagement.ViewModels;

namespace PlasticFactoryManagement.Controllers;
public class AccountController(SignInManager<ApplicationUser> signIn) : Controller
{
    [AllowAnonymous, HttpGet]
    public IActionResult Login() => View(new LoginViewModel());
    [AllowAnonymous, HttpPost]
    public async Task<IActionResult> Login(LoginViewModel f)
    {
        if (ModelState.IsValid)
        {
            var r = await signIn.PasswordSignInAsync(f.Email, f.Password, false, true);
            if (r.Succeeded)
                return RedirectToAction("Index", "Home");
            ModelState.AddModelError("", "بيانات الدخول غير صحيحة أو الحساب مقفل مؤقتاً");
        }

        return View(f);
    }

    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await signIn.SignOutAsync();
        return RedirectToAction(nameof(Login));
    }

    public IActionResult Denied() => Content("ليس لديك صلاحية للاطلاع على هذه البيانات");
}
