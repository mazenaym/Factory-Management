using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;
using PlasticFactoryManagement.Services;

namespace PlasticFactoryManagement.Controllers;
[Authorize(Policy = "Finance")]
public class PaymentsController(ApplicationDbContext db, LedgerService ledger, TreasuryService treasury) : FactoryController
{
    public async Task<IActionResult> Pay(int partyId = 0, int? documentId = null)
    {
        ViewBag.Parties = await db.Parties.Where(x => x.IsActive).OrderBy(x => x.Name).ToListAsync();
        ViewBag.Party = await db.Parties.FindAsync(partyId);
        ViewBag.CashAccounts = await treasury.ActiveAccounts();
        return View(new RecordPaymentViewModel { PartyId = partyId, DocumentId = documentId });
    }

    [HttpPost]
    public async Task<IActionResult> Pay(RecordPaymentViewModel f)
    {
        if (ModelState.IsValid && await Attempt(() => ledger.Pay(f)))
            return Redirect(DocumentLinks.Party(await db.Parties.SingleAsync(x => x.Id == f.PartyId)));
        ViewBag.Parties = await db.Parties.Where(x => x.IsActive).OrderBy(x => x.Name).ToListAsync();
        ViewBag.Party = await db.Parties.FindAsync(f.PartyId);
        ViewBag.CashAccounts = await treasury.ActiveAccounts();
        return View(f);
    }

    [HttpPost]
    public async Task<IActionResult> CancelPayment(int id, int partyId, string reason)
    {
        if (!await Attempt(() => ledger.CancelPayment(id, reason)))
            TempData["Error"] = string.Join(" ", ModelState.Values.SelectMany(x => x.Errors).Select(x => x.ErrorMessage));
        return Redirect(DocumentLinks.Party(await db.Parties.SingleAsync(x => x.Id == partyId)));
    }
}
