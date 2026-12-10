using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;
using PlasticFactoryManagement.Services;

namespace PlasticFactoryManagement.Controllers;
// TASK-054: discount limits, payment terms, party terms, aging. Admin/Owner only (balances and credit are finance data).
[Authorize(Policy = "Finance")]
public class CommercialTermsController(ApplicationDbContext db, PriceListService service, CommercialService commercial, AgingService aging) : FactoryController
{
    public async Task<IActionResult> Index()
    {
        var settings = await commercial.Settings();
        ViewBag.Terms = await db.Set<PaymentTerm>().AsNoTracking().OrderBy(x => x.DaysNet).ThenBy(x => x.Name).ToListAsync();
        return View(new CommercialSettingsViewModel { MaxLineDiscountPercent = settings.MaxLineDiscountPercent, MaxDocumentDiscountPercent = settings.MaxDocumentDiscountPercent });
    }

    [HttpPost]
    public async Task<IActionResult> SaveSettings(CommercialSettingsViewModel input)
    {
        if (!ModelState.IsValid || !await Attempt(() => service.SaveSettings(input)))
            TempData["Error"] = Errors();
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> SaveTerm(EditPaymentTermViewModel input)
    {
        if (!ModelState.IsValid || !await Attempt(() => service.SaveTerm(input)))
            TempData["Error"] = Errors();
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Party(int id)
    {
        var party = await db.Parties.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id);
        if (party == null) return NotFound();
        var terms = await db.Set<PartyCommercialTerms>().AsNoTracking().SingleOrDefaultAsync(x => x.PartyId == id);
        await PartyChoices(party);
        return View(new EditPartyTermsViewModel { PartyId = id, DefaultPaymentTermId = terms?.DefaultPaymentTermId, PriceListId = terms?.PriceListId, CreditLimit = terms?.CreditLimit, MaxOverdueDays = terms?.MaxOverdueDays });
    }

    [HttpPost]
    public async Task<IActionResult> Party(EditPartyTermsViewModel input)
    {
        var party = await db.Parties.AsNoTracking().SingleOrDefaultAsync(x => x.Id == input.PartyId);
        if (party == null) return NotFound();
        if (ModelState.IsValid && await Attempt(() => service.SavePartyTerms(input)))
            return Redirect(party.Kind == PartyKind.Customer ? "/Customers/Details/" + party.Id : "/Suppliers/Details/" + party.Id);
        await PartyChoices(party);
        return View(input);
    }

    // Form helper: the party's default payment term (sale / purchase create).
    public async Task<IActionResult> PartyDefaults(int partyId) =>
        Json(new { paymentTermId = await db.Set<PartyCommercialTerms>().Where(x => x.PartyId == partyId).Select(x => x.DefaultPaymentTermId).SingleOrDefaultAsync() });

    public async Task<IActionResult> Aging(PartyKind kind = PartyKind.Customer, DateOnly? asOf = null, int page = 1)
    {
        page = Math.Max(1, page);
        var date = asOf ?? BusinessClock.Today;
        var rows = await aging.Report(kind, date);
        var model = new AgingPageViewModel { Kind = kind, AsOf = date, Page = page, TotalParties = rows.Count, Unlinked = rows.Sum(x => x.Unlinked), Rows = rows.Skip((page - 1) * 50).Take(50).ToList() };
        for (var i = 0; i < 5; i++) model.Totals[i] = rows.Sum(x => x.Buckets[i]);
        ViewBag.Page = page;
        ViewBag.HasNext = rows.Count > page * 50;
        return View(model);
    }

    public async Task<IActionResult> AgingParty(int id, DateOnly? asOf = null)
    {
        var party = await db.Parties.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id);
        if (party == null) return NotFound();
        var date = asOf ?? BusinessClock.Today;
        ViewBag.Party = party;
        ViewBag.AsOf = date;
        return View((await aging.Report(party.Kind, date, id)).SingleOrDefault() ?? new AgingPartyRow { PartyId = id, Name = party.Name });
    }

    private async Task PartyChoices(Party party)
    {
        var kind = party.Kind == PartyKind.Customer ? PriceListKind.Sales : PriceListKind.Purchase;
        ViewBag.Party = party;
        ViewBag.Terms = await db.Set<PaymentTerm>().AsNoTracking().Where(x => x.IsActive).OrderBy(x => x.DaysNet).ToListAsync();
        ViewBag.Lists = await db.Set<PriceList>().AsNoTracking().Where(x => x.Kind == kind).OrderBy(x => x.Name).ToListAsync();
        if (party.Kind == PartyKind.Customer) ViewBag.Credit = await commercial.Credit(party.Id, BusinessClock.Today);
    }

    private string Errors() => string.Join(" ", ModelState.Values.SelectMany(x => x.Errors).Select(x => x.ErrorMessage));
}
