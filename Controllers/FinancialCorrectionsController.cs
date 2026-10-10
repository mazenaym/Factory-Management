using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PlasticFactoryManagement.Services;

namespace PlasticFactoryManagement.Controllers;

[Authorize(Policy = "Finance")]
public class FinancialCorrectionsController(FinancialCorrectionService service) : FactoryController
{
    public async Task<IActionResult> Reverse(FinancialCorrectionKind kind, int id)
    {
        var model = new ReverseFinancialViewModel { Kind = kind, Id = id };
        return await service.Preview(model) ? View(model) : NotFound();
    }

    [HttpPost]
    public async Task<IActionResult> Reverse(ReverseFinancialViewModel input)
    {
        if (ModelState.IsValid && await Attempt(() => service.Reverse(input)))
            return RedirectToAction(nameof(Reverse), new { kind = input.Kind, id = input.Id });
        return await service.Preview(input, preserveVersion: true) ? View(input) : NotFound();
    }
}
