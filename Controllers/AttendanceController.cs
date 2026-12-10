using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;
using PlasticFactoryManagement.Services;

namespace PlasticFactoryManagement.Controllers;
[Authorize(Policy = "Finance")]
public class AttendanceController(ApplicationDbContext db, AttendanceService service, ReportService reports) : FactoryController
{
    public async Task<IActionResult> Index(DateOnly? from, DateOnly? to, int page = 1)
    {
        return View(await reports.Get("Attendance", from, to, page));
    }

    public async Task<IActionResult> Create()
    {
        await Choices();
        return View(new RecordAttendanceViewModel());
    }

    public async Task<IActionResult> Edit(int id)
    {
        var attendance = await EditContext(id);
        if (attendance == null) return NotFound();
        return View(new EditAttendanceViewModel { Id = id, OriginalRowVersion = Convert.ToBase64String(attendance.Version),
            Status = attendance.Status, DayFraction = attendance.DayFraction, OvertimeHours = attendance.OvertimeHours, Notes = attendance.Notes });
    }

    [HttpPost]
    public async Task<IActionResult> Edit(EditAttendanceViewModel input)
    {
        if (ModelState.IsValid && await Attempt(() => service.Correct(input)))
            return RedirectToAction(nameof(Edit), new { id = input.Id });
        // Keep the submitted values and original token on validation or concurrency failure.
        return await EditContext(input.Id) == null ? NotFound() : View(input);
    }

    private async Task<Attendance?> EditContext(int id)
    {
        var attendance = await db.Set<Attendance>().AsNoTracking().Include(x => x.Worker).SingleOrDefaultAsync(x => x.Id == id);
        if (attendance == null) return null;
        ViewBag.Attendance = attendance;
        ViewBag.IsLocked = await db.Set<PayrollLine>().AnyAsync(x => x.WorkerId == attendance.WorkerId && x.Payroll.Status != PayrollStatus.Draft
            && x.Payroll.Start <= attendance.Date && x.Payroll.End >= attendance.Date);
        ViewBag.Drafts = await db.Set<PayrollLine>().AsNoTracking().Include(x => x.Payroll).Where(x => x.WorkerId == attendance.WorkerId && x.Payroll.Status == PayrollStatus.Draft
            && x.Payroll.Start <= attendance.Date && x.Payroll.End >= attendance.Date).ToListAsync();
        ViewBag.Corrections = await db.Set<AttendanceCorrection>().AsNoTracking().Include(x => x.PayrollChanges).ThenInclude(x => x.PayrollLine).ThenInclude(x => x.Payroll)
            .Where(x => x.AttendanceId == id).OrderByDescending(x => x.Id).Take(50).ToListAsync();
        return attendance;
    }

    [HttpPost]
    public async Task<IActionResult> Create(RecordAttendanceViewModel input)
    {
        if (ModelState.IsValid && await Attempt(() => service.Create(input)))
            return RedirectToAction(nameof(Index));
        await Choices();
        return View(input);
    }

    public async Task<IActionResult> Day(DateOnly? date, string? shift)
    {
        var selected = date ?? BusinessClock.Today;
        var model = new DailyAttendanceViewModel { Date = selected };
        var workers = await db.Set<Worker>().Where(x => x.IsActive && x.StartDate <= selected).OrderBy(x => x.Name).ToListAsync();
        var recorded = await db.Set<Attendance>().Include(x => x.Worker).Where(x => x.Date == selected).OrderBy(x => x.Worker.Name).ToListAsync();
        var locked = await LockedWorkers(selected);
        var inShift = (Worker w) => string.IsNullOrEmpty(shift) || w.Shift == shift;
        model.Rows = workers.Where(w => inShift(w) && !recorded.Any(a => a.WorkerId == w.Id) && !locked.Any(x => x.WorkerId == w.Id))
            .Select(w => new DailyAttendanceRowViewModel { WorkerId = w.Id, Name = w.Name, JobTitle = w.JobTitle, WorkerShift = w.Shift, Shift = w.Shift }).ToList();
        ViewBag.Locked = locked.Where(x => inShift(x.Worker)).ToList();
        ViewBag.Recorded = recorded.Where(x => inShift(x.Worker)).ToList();
        ViewBag.Shift = shift ?? "";
        ViewBag.Shifts = workers.Select(w => w.Shift).Where(s => s != "").Distinct().Order().ToList();
        ViewBag.TotalWorkers = workers.Count;
        ViewBag.AllRecorded = recorded;
        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Day(DailyAttendanceViewModel input)
    {
        if (ModelState.IsValid && await Attempt(() => service.CreateDay(input)))
            return RedirectToAction(nameof(Day), new { date = input.Date.ToString("yyyy-MM-dd"), shift = Request.Form["shiftFilter"].ToString() });
        var workers = await db.Set<Worker>().ToDictionaryAsync(x => x.Id);
        foreach (var row in input.Rows)
        {
            workers.TryGetValue(row.WorkerId, out var w);
            row.Name = w?.Name ?? "عامل غير موجود"; row.JobTitle = w?.JobTitle ?? ""; row.WorkerShift = w?.Shift ?? "";
        }
        var recorded = await db.Set<Attendance>().Include(x => x.Worker).Where(x => x.Date == input.Date).OrderBy(x => x.Worker.Name).ToListAsync();
        ViewBag.Recorded = recorded; ViewBag.AllRecorded = recorded;
        ViewBag.Locked = await LockedWorkers(input.Date);
        ViewBag.Shift = ""; ViewBag.Shifts = workers.Values.Where(x => x.IsActive && x.Shift != "").Select(x => x.Shift).Distinct().Order().ToList();
        ViewBag.TotalWorkers = workers.Values.Count(x => x.IsActive && x.StartDate <= input.Date);
        return View(input);
    }

    private Task<List<PayrollLine>> LockedWorkers(DateOnly date) => db.Set<PayrollLine>().Include(x => x.Worker).Include(x => x.Payroll)
        .Where(x => x.Payroll.Status != PayrollStatus.Draft && x.Payroll.Start <= date && x.Payroll.End >= date).ToListAsync();

    private Task Choices()
    {
        return LoadChoices();
    }

    private async Task LoadChoices()
    {
        ViewBag.Workers = await db.Set<Worker>().Where(x => x.IsActive).ToListAsync();
        await Task.CompletedTask;
    }

    private async Task Feedback(Func<Task> action)
    {
        if (!await Attempt(action))
            TempData["Error"] = string.Join(" ", ModelState.Values.SelectMany(x => x.Errors).Select(x => x.ErrorMessage));
    }
}
