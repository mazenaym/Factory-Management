using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;
using PlasticFactoryManagement.Services;

namespace PlasticFactoryManagement.Controllers;
[Authorize(Policy = "Finance")]
public class CustomersController(ApplicationDbContext db, CustomerService service, CommercialService commercial) : FactoryController
{
    [HttpPost]
    public async Task<IActionResult> CreateInline(CreatePartyInlineViewModel input)
    {
        int id = 0;
        if (ModelState.IsValid && await Attempt(async () => id = await service.Save(new EditCustomerViewModel { Name = input.Name, Phone = input.Phone })))
        {
            TempData.Remove("Success");
            return Json(new { id, name = input.Name });
        }
        return BadRequest(new { errors = ModelState.Values.SelectMany(x => x.Errors).Select(x => x.ErrorMessage) });
    }

    public async Task<IActionResult> Index(string? q, int page = 1)
    {
        ViewBag.Page = Math.Max(1, page);
        return View(await db.Set<Party>().Where(x => x.Kind == PartyKind.Customer).Where(x => q == null || x.Name.Contains(q)).OrderBy(x => x.Name).Skip((Math.Max(1, page) - 1) * 50).Take(50).ToListAsync());
    }

    public async Task<IActionResult> Edit(int id = 0)
    {
        var input = new EditCustomerViewModel();
        if (id != 0)
        {
            var entity = await db.Set<Party>().AsNoTracking().Where(x => x.Kind == PartyKind.Customer).SingleOrDefaultAsync(x => x.Id == id);
            if (entity == null)
                return NotFound();
            input = new EditCustomerViewModel
            {
                Id = entity.Id,
                OriginalRowVersion = Convert.ToBase64String(entity.Version),
                Name = entity.Name,
                Phone = entity.Phone,
                Address = entity.Address,
                Notes = entity.Notes,
                IsActive = entity.IsActive
            };
        }

        return View(input);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(EditCustomerViewModel input)
    {
        if (ModelState.IsValid && await Attempt(() => service.Save(input)))
            return RedirectToAction(nameof(Index));
        return View(input);
    }

    public async Task<IActionResult> Details(int id)
    {
        var party = await db.Parties.SingleOrDefaultAsync(x => x.Id == id && x.Kind == PartyKind.Customer);
        if (party == null)
            return NotFound();
        ViewBag.Entries = await db.Set<LedgerEntry>().Include(x => x.Document).Where(x => x.PartyId == id).OrderBy(x => x.Date).ThenBy(x => x.Id).ToListAsync();
        ViewBag.Documents = await db.Documents.Where(x => x.PartyId == id).OrderByDescending(x => x.Id).ToListAsync();
        ViewBag.Payments = await db.Set<PartyPayment>().Where(x => x.PartyId == id).OrderByDescending(x => x.Id).ToListAsync();
        ViewBag.Credit = await commercial.Credit(id, BusinessClock.Today); // TASK-054 customer card
        return View(party);
    }
}
