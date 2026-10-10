using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Controllers;
using PlasticFactoryManagement.Data;
using PlasticFactoryManagement.Services;
using PayrollEntity = PlasticFactoryManagement.Models.Workers.Payroll;

namespace PlasticFactoryManagement.Tests.Payroll;

public static class AttendanceCorrectionTests
{
    private static EditAttendanceViewModel Copy(EditAttendanceViewModel input) => JsonSerializer.Deserialize<EditAttendanceViewModel>(JsonSerializer.Serialize(input))!;

    public static async Task Run(ApplicationDbContext db, IServiceProvider services, Action<bool, string> check, Func<Func<Task>, string, Task> reject)
    {
        var start = BusinessClock.Today.AddDays(21);
        var worker = new Worker { Name = "Attendance correction worker", StartDate = start, WeeklyWage = 1000, OvertimeRate = 20 };
        db.Add(worker);
        await db.SaveChangesAsync();
        var workers = await db.Set<Worker>().Where(x => x.IsActive && x.StartDate <= start.AddDays(6)).Select(x => x.Id).ToListAsync();
        foreach (var id in workers)
        {
            db.Add(new Attendance { WorkerId = id, Date = start, Status = id == worker.Id ? AttendanceStatus.Absent : AttendanceStatus.Present, DayFraction = id == worker.Id ? 0 : 1, Notes = "original day" });
            db.Add(new Attendance { WorkerId = id, Date = start.AddDays(1), Status = AttendanceStatus.Present, DayFraction = 1, OvertimeHours = id == worker.Id ? 1.25m : 0 });
        }
        db.Add(new WorkerAdvance { WorkerId = worker.Id, Date = start, Amount = 800 });
        await db.SaveChangesAsync();
        var payrollService = services.GetRequiredService<PayrollService>();
        var payrollId = await payrollService.Generate(start, 2);
        var lineId = await db.Set<PayrollLine>().Where(x => x.PayrollId == payrollId && x.WorkerId == worker.Id).Select(x => x.Id).SingleAsync();
        await payrollService.Adjust(lineId, 10, "approved manual addition");
        var attendanceId = await db.Set<Attendance>().Where(x => x.WorkerId == worker.Id && x.Date == start).Select(x => x.Id).SingleAsync();

        IServiceScope Scope()
        {
            var scope = services.CreateScope();
            scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Database.SetConnectionString(db.Database.GetConnectionString());
            return scope;
        }
        AttendanceController Controller(IServiceProvider sp)
        {
            var controller = ActivatorUtilities.CreateInstance<AttendanceController>(sp);
            controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { RequestServices = sp },
                RouteData = new Microsoft.AspNetCore.Routing.RouteData(),
                ActionDescriptor = new Microsoft.AspNetCore.Mvc.Controllers.ControllerActionDescriptor()
            };
            return controller;
        }
        async Task<EditAttendanceViewModel> Form(int id)
        {
            using var scope = Scope();
            var view = (ViewResult)await Controller(scope.ServiceProvider).Edit(id);
            var form = (EditAttendanceViewModel)view.Model!;
            form.Reason = "correct incorrectly recorded day";
            return form;
        }
        async Task<int> Correct(EditAttendanceViewModel form)
        {
            using var scope = Scope();
            var sp = scope.ServiceProvider;
            var accessor = sp.GetRequiredService<IHttpContextAccessor>();
            var previous = accessor.HttpContext;
            accessor.HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Name, "attendance-reviewer")], "test")) };
            try { return await sp.GetRequiredService<AttendanceService>().Correct(form); }
            finally { accessor.HttpContext = previous; }
        }
        async Task<string> State() => JsonSerializer.Serialize(new
        {
            Attendance = await db.Set<Attendance>().AsNoTracking().Where(x => x.Id == attendanceId).Select(x => new { x.Status, x.DayFraction, x.OvertimeHours, x.Notes, x.Version, x.CreatedBy, x.CreatedAt }).SingleAsync(),
            Line = await db.Set<PayrollLine>().AsNoTracking().Where(x => x.Id == lineId).Select(x => new { x.AbsenceDeduction, x.Overtime, x.AdvanceDeduction, x.Adjustment, x.Net, x.Version }).SingleAsync(),
            History = await db.Set<AttendanceCorrection>().CountAsync(), PayrollHistory = await db.Set<PayrollAttendanceCorrection>().CountAsync(),
            Requests = await db.Set<FinancialRequest>().CountAsync()
        });

        var form = await Form(attendanceId);
        var original = await db.Set<Attendance>().AsNoTracking().SingleAsync(x => x.Id == attendanceId);
        var initial = await db.Set<PayrollLine>().AsNoTracking().SingleAsync(x => x.Id == lineId);
        check(initial.AbsenceDeduction == 500 && initial.Overtime == 25 && initial.AdvanceDeduction == 525 && initial.Net == 10 && initial.OvertimeRate == 20, "draft stores original attendance totals and overtime rate snapshot");

        // Later worker rate edits must not reprice an existing draft's correction.
        worker.WeeklyWage = 9999;
        worker.OvertimeRate = 99;
        await db.SaveChangesAsync();
        form.Status = AttendanceStatus.PartialDay;
        form.DayFraction = .625m;
        form.OvertimeHours = 2.125m;
        form.Notes = "corrected partial day";
        var beforeInvalid = await State();
        foreach (var (name, mutate) in new (string, Action<EditAttendanceViewModel>)[]
        {
            ("reason", f => f.Reason = "  "), ("reason length", f => f.Reason = new string('x', 1001)),
            ("status", f => f.Status = (AttendanceStatus)999), ("partial zero", f => f.DayFraction = 0),
            ("partial one", f => f.DayFraction = 1), ("fraction precision", f => f.DayFraction = .6251m),
            ("negative overtime", f => f.OvertimeHours = -1), ("overtime limit", f => f.OvertimeHours = 25),
            ("overtime precision", f => f.OvertimeHours = 2.1251m), ("missing token", f => f.OriginalRowVersion = ""),
            ("invalid token", f => f.OriginalRowVersion = "invalid"), ("empty key", f => f.RequestKey = Guid.Empty),
            ("missing attendance", f => f.Id = int.MaxValue)
        })
        {
            var invalid = Copy(form);
            invalid.RequestKey = Guid.NewGuid();
            mutate(invalid);
            await reject(() => Correct(invalid), "attendance correction rejects " + name);
        }
        check(beforeInvalid == await State(), "invalid corrections leave attendance, draft and audit unchanged");

        var started = DateTime.UtcNow;
        var race = await Task.WhenAll(Correct(Copy(form)), Correct(Copy(form)));
        check(race[0] == race[1], "concurrent attendance correction replay returns same history ID");
        var corrected = await db.Set<Attendance>().AsNoTracking().SingleAsync(x => x.Id == attendanceId);
        var line = await db.Set<PayrollLine>().AsNoTracking().SingleAsync(x => x.Id == lineId);
        check(corrected.Status == AttendanceStatus.PartialDay && corrected.DayFraction == .625m && corrected.OvertimeHours == 2.125m
            && corrected.WorkerId == original.WorkerId && corrected.Date == original.Date && corrected.CreatedAt == original.CreatedAt && corrected.CreatedBy == original.CreatedBy, "correction preserves original day identity and creation audit");
        check(line.BaseWage == 1000 && line.OvertimeRate == 20 && line.AbsenceDeduction == 187.50m && line.Overtime == 67.50m && line.AdvanceDeduction == 800 && line.Net == 90,
            "partial day correction refreshes absence, overtime, capped advance and net using saved rates");
        check(line.Adjustment == 10 && line.AdjustmentReason == "approved manual addition", "attendance correction preserves manual payroll adjustment and reason");
        check(!await db.Set<AdvanceDeduction>().AnyAsync(x => x.PayrollLineId == lineId), "draft recalculation does not consume worker advances");
        var history = await db.Set<AttendanceCorrection>().AsNoTracking().Include(x => x.PayrollChanges).SingleAsync(x => x.Id == race[0]);
        check(history.PreviousStatus == AttendanceStatus.Absent && history.NewStatus == AttendanceStatus.PartialDay && history.PreviousDayFraction == 0 && history.NewDayFraction == .625m
            && history.PreviousOvertimeHours == 0 && history.NewOvertimeHours == 2.125m && history.PreviousNotes == "original day" && history.NewNotes == form.Notes
            && history.Reason == form.Reason && history.CreatedBy == "attendance-reviewer" && history.CreatedAt >= started, "history retains exact previous/new values, reason and server execution user/time");
        var payrollChange = history.PayrollChanges.Single();
        check(payrollChange.PreviousAbsenceDeduction == 500 && payrollChange.NewAbsenceDeduction == 187.50m && payrollChange.PreviousOvertime == 25 && payrollChange.NewOvertime == 67.50m
            && payrollChange.PreviousAdvanceDeduction == 525 && payrollChange.NewAdvanceDeduction == 800 && payrollChange.PreviousNet == 10 && payrollChange.NewNet == 90, "payroll recalculation audit retains before/after financial values");
        var afterReplay = await State();
        check(await Correct(form) == race[0] && afterReplay == await State(), "correction replay does not repeat draft or history changes");
        var changedPayload = Copy(form);
        changedPayload.Reason = "changed reason";
        await reject(() => Correct(changedPayload), "attendance correction key rejects changed payload");

        var stale = Copy(form);
        stale.RequestKey = Guid.NewGuid();
        stale.Notes = "stale overwrite";
        using (var scope = Scope())
        {
            var controller = Controller(scope.ServiceProvider);
            var result = await controller.Edit(stale);
            check(result is ViewResult view && ReferenceEquals(view.Model, stale) && !controller.ModelState.IsValid
                && controller.ModelState.Values.SelectMany(x => x.Errors).Any(x => x.ErrorMessage == RowVersionGuard.ConflictMessage), "stale correction retains submitted values and displays conflict");
        }
        check(afterReplay == await State(), "stale correction rolls back attendance, draft, history and key atomically");

        var present = await Form(attendanceId);
        present.Status = AttendanceStatus.Present;
        await Correct(present);
        line = await db.Set<PayrollLine>().AsNoTracking().SingleAsync(x => x.Id == lineId);
        check(line.AbsenceDeduction == 0 && line.Overtime == 67.50m && line.Net == 277.50m, "present correction normalizes full day and refreshes draft");
        var unchanged = await Form(attendanceId);
        await reject(() => Correct(unchanged), "no-op attendance correction does not create history");

        // Correction/finalization share one posting lock: finalize either sees the correction,
        // or locks the attendance before the correction is allowed to execute.
        var competing = await Form(attendanceId);
        competing.OvertimeHours = 3;
        async Task<bool> CompetingCorrection()
        {
            try { await Correct(competing); return true; }
            catch (BusinessException) { return false; }
        }
        async Task Finalize()
        {
            using var scope = Scope();
            await scope.ServiceProvider.GetRequiredService<PayrollService>().FinalizePayroll(payrollId);
        }
        var correctionTask = CompetingCorrection();
        await Task.WhenAll(correctionTask, Finalize());
        var finalAttendance = await db.Set<Attendance>().AsNoTracking().SingleAsync(x => x.Id == attendanceId);
        var finalizedLine = await db.Set<PayrollLine>().AsNoTracking().SingleAsync(x => x.Id == lineId);
        check(finalizedLine.Overtime == Rules.Money((finalAttendance.OvertimeHours + 1.25m) * 20)
            && finalizedLine.Net == 1000 + finalizedLine.Overtime - 800 + 10, "concurrent finalize sees a consistent corrected payroll snapshot");
        var lockedForm = await Form(attendanceId);
        lockedForm.Notes = "locked edit";
        await reject(() => Correct(lockedForm), "finalized payroll locks attendance correction");
        db.ChangeTracker.Clear();
        await payrollService.MarkPaid(payrollId);
        await reject(() => Correct(lockedForm), "paid payroll locks attendance correction");
        check(await Correct(form) == race[0], "successful correction replay remains harmless after payroll approval");
        check(await db.Set<AdvanceDeduction>().Where(x => x.PayrollLineId == lineId).SumAsync(x => x.Amount) == 800, "corrected advance deduction is consumed once at approval");
        using (var scope = Scope())
        {
            var controller = Controller(scope.ServiceProvider);
            await controller.Edit(attendanceId);
            check((bool)controller.ViewBag.IsLocked && ((List<AttendanceCorrection>)controller.ViewBag.Corrections).Count >= 2, "approved attendance page exposes read-only correction history");
        }

        // A negative manual adjustment can invalidate a corrected draft; roll everything back.
        var negativeDay = new Attendance { WorkerId = worker.Id, Date = start.AddDays(7), Status = AttendanceStatus.Present, DayFraction = 1 };
        var negativePayroll = new PayrollEntity { Number = "ATTENDANCE-NEGATIVE", Start = start.AddDays(7), End = start.AddDays(13), WorkingDays = 1,
            Lines = [new() { WorkerId = worker.Id, BaseWage = 100, OvertimeRate = 0, Adjustment = -5, AdjustmentReason = "manual deduction", Net = 95 }] };
        db.AddRange(negativeDay, negativePayroll);
        await db.SaveChangesAsync();
        var negative = await Form(negativeDay.Id);
        negative.Status = AttendanceStatus.Absent;
        var historyCount = await db.Set<AttendanceCorrection>().CountAsync();
        await reject(() => Correct(negative), "negative payroll net rejects attendance correction");
        check(await db.Set<Attendance>().AsNoTracking().AnyAsync(x => x.Id == negativeDay.Id && x.Status == AttendanceStatus.Present)
            && await db.Set<PayrollLine>().AsNoTracking().AnyAsync(x => x.PayrollId == negativePayroll.Id && x.Net == 95)
            && await db.Set<AttendanceCorrection>().CountAsync() == historyCount && !await db.Set<FinancialRequest>().AnyAsync(x => x.RequestKey == negative.RequestKey), "failed recalculation rolls back day, draft, audit and request key");

        var standalone = new Attendance { WorkerId = worker.Id, Date = start.AddDays(14), Status = AttendanceStatus.Absent, DayFraction = 0 };
        db.Add(standalone);
        await db.SaveChangesAsync();
        var standaloneForm = await Form(standalone.Id);
        standaloneForm.Status = AttendanceStatus.Present;
        var standaloneHistoryId = await Correct(standaloneForm);
        check(await db.Set<AttendanceCorrection>().AnyAsync(x => x.Id == standaloneHistoryId && !x.PayrollChanges.Any()), "unapproved day can be corrected before any payroll exists");
        var report = await services.GetRequiredService<ReportService>().Get("Attendance", start, start, 1, workerId: worker.Id);
        check(report.ActionLinks.Values.Single() == "/Attendance/Edit/" + attendanceId, "attendance report links to correction history");
    }
}
