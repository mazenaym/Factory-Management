using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;
using PlasticFactoryManagement.Services;

namespace PlasticFactoryManagement.Controllers;
[Authorize(Policy = "Finance")]
public class WorkersController(ApplicationDbContext db, WorkerService service) : FactoryController
{
    public async Task<IActionResult> Index(string? q, int page = 1)
    {
        ViewBag.Page = Math.Max(1, page);
        var today = BusinessClock.Today;
        return View(await db.Set<Worker>().Where(x => q == null || x.Name.Contains(q)).OrderByDescending(x => x.IsActive).ThenBy(x => x.Name).Skip((Math.Max(1, page) - 1) * 50).Take(50)
            .Select(x => new WorkerSummaryViewModel { Worker = x, TodayStatus = db.Set<Attendance>().Where(a => a.WorkerId == x.Id && a.Date == today).Select(a => (AttendanceStatus?)a.Status).FirstOrDefault(), AdvanceBalance = db.Set<WorkerAdvance>().Where(a => a.Correction == null && a.WorkerId == x.Id).Sum(a => a.Amount - a.DeductedAmount) }).ToListAsync());
    }

    public async Task<IActionResult> Details(int id)
    {
        var worker = await db.Set<Worker>().FindAsync(id);
        if (worker == null) return NotFound();
        return View(new WorkerAccountViewModel
        {
            Worker = worker,
            AdvanceBalance = await db.Set<WorkerAdvance>().Where(x => x.Correction == null && x.WorkerId == id).SumAsync(x => x.Amount - x.DeductedAmount),
            Attendance = await db.Set<Attendance>().Where(x => x.WorkerId == id).OrderByDescending(x => x.Date).Take(31).ToListAsync(),
            Advances = await db.Set<WorkerAdvance>().Where(x => x.WorkerId == id).OrderByDescending(x => x.Date).Take(30).ToListAsync(),
            Payroll = await db.Set<PayrollLine>().Include(x => x.Payroll).Where(x => x.WorkerId == id).OrderByDescending(x => x.Payroll.Start).Take(12).ToListAsync()
        });
    }

    public async Task<IActionResult> Edit(int id = 0)
    {
        var input = new EditWorkerViewModel();
        if (id != 0)
        {
            var entity = await db.Set<Worker>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == id);
            if (entity == null)
                return NotFound();
            input = new EditWorkerViewModel
            {
                Id = entity.Id,
                OriginalRowVersion = Convert.ToBase64String(entity.Version),
                Name = entity.Name,
                Phone = entity.Phone,
                JobTitle = entity.JobTitle,
                Shift = entity.Shift,
                WeeklyWage = entity.WeeklyWage,
                OvertimeRate = entity.OvertimeRate,
                StartDate = entity.StartDate,
                IsActive = entity.IsActive,
                Notes = entity.Notes
            };
        }

        return View(input);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(EditWorkerViewModel input)
    {
        if (ModelState.IsValid && await Attempt(() => service.Save(input)))
            return RedirectToAction(nameof(Index));
        return View(input);
    }
}

