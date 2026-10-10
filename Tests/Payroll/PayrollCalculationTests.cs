using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;
using PlasticFactoryManagement.Services;

namespace PlasticFactoryManagement.Tests.Payroll;
public static class PayrollCalculationTests
{
    public static async Task Run(ApplicationDbContext db, IServiceProvider sp, DateOnly date, Action<bool, string> Check, Func<Func<Task>, string, Task> Reject)
    {
        var worker = new Worker
        {
            Name = "Worker",
            WeeklyWage = 2100,
            OvertimeRate = 25,
            StartDate = date
        };
        db.Add(worker);
        await db.SaveChangesAsync();
        for (int i = 0; i < 6; i++)
            await sp.GetRequiredService<AttendanceService>().Create(new RecordAttendanceViewModel { WorkerId = worker.Id, Date = date.AddDays(i), AttendanceStatus = i == 0 ? AttendanceStatus.Absent : AttendanceStatus.Present, OvertimeHours = i == 1 ? 8 : 0 });
        await sp.GetRequiredService<WorkerAdvanceService>().Create(new CreateAdvanceViewModel { WorkerId = worker.Id, Date = date, Amount = 500 });
        var payroll = sp.GetRequiredService<PayrollService>();
        var pay = await payroll.Generate(date, 6);
        Check((await db.Set<PayrollLine>().SingleAsync()).Net == 1450, "payroll absence overtime advance");
        await payroll.FinalizePayroll(pay);
        await Reject(() => payroll.FinalizePayroll(pay), "replayed finalization cannot mark payroll paid");
        await payroll.MarkPaid(pay);
        Check((await db.Set<WorkerAdvance>().SingleAsync()).DeductedAmount == 500, "advance deduction once");
        await Reject(() => sp.GetRequiredService<AttendanceService>().Create(new RecordAttendanceViewModel { WorkerId = worker.Id, Date = date, AttendanceStatus = AttendanceStatus.Present }), "finalized attendance locked");
        await Reject(() => sp.GetRequiredService<PayrollService>().Generate(date.AddDays(1), 6), "overlapping payroll rejected");
    }

    public static async Task RunPeriod(ApplicationDbContext db, IServiceProvider sp, DateOnly date, Action<bool, string> Check, Func<Func<Task>, string, Task> Reject)
    {
        var start = date.AddDays(500);
        var worker = new Worker { Name = "Period worker", WeeklyWage = 2100, OvertimeRate = 25, StartDate = start };
        db.Add(worker);
        await db.SaveChangesAsync();
        var payroll = sp.GetRequiredService<PayrollService>();
        var end = start.AddDays(9);
        var newcomer = new Worker { Name = "Period newcomer", WeeklyWage = 600, StartDate = end.AddDays(-1) };
        db.Add(newcomer);
        await db.SaveChangesAsync();
        var attendance = sp.GetRequiredService<AttendanceService>();
        await attendance.Create(new RecordAttendanceViewModel { WorkerId = worker.Id, Date = start, AttendanceStatus = AttendanceStatus.Present, OvertimeHours = 2 });
        await attendance.Create(new RecordAttendanceViewModel { WorkerId = worker.Id, Date = start.AddDays(1), AttendanceStatus = AttendanceStatus.Absent });
        await attendance.Create(new RecordAttendanceViewModel { WorkerId = worker.Id, Date = start.AddDays(2), AttendanceStatus = AttendanceStatus.PartialDay, DayFraction = .5m });
        await attendance.Create(new RecordAttendanceViewModel { WorkerId = worker.Id, Date = end, AttendanceStatus = AttendanceStatus.Present });
        await attendance.Create(new RecordAttendanceViewModel { WorkerId = newcomer.Id, Date = end, AttendanceStatus = AttendanceStatus.Present });
        await Reject(() => payroll.GeneratePeriod(end, start), "period rejects reversed dates");
        var periodId = await payroll.GeneratePeriod(start, end);
        var periodLine = await db.Set<PayrollLine>().SingleAsync(x => x.PayrollId == periodId && x.WorkerId == worker.Id);
        Check(periodLine.DailyWage == 350 && periodLine.PresentDays == 2 && periodLine.AbsentDays == 7 && periodLine.UnrecordedDays == 6
            && periodLine.PartialDays == 1 && periodLine.PaidDayFraction == 2.5m && periodLine.BaseWage == 3500 && periodLine.AbsenceDeduction == 2625
            && periodLine.Overtime == 50 && periodLine.Net == 925, "custom inclusive period pays recorded fractions and counts missing days as absent");
        var newcomerLine = await db.Set<PayrollLine>().SingleAsync(x => x.PayrollId == periodId && x.WorkerId == newcomer.Id);
        Check(newcomerLine.BaseWage == 200 && newcomerLine.AbsentDays == 1 && newcomerLine.Net == 100, "period excludes days before employment");
        await attendance.Create(new RecordAttendanceViewModel { WorkerId = worker.Id, Date = start.AddDays(3), AttendanceStatus = AttendanceStatus.Present });
        Check(periodLine.Net == 1275 && periodLine.PresentDays == 3 && periodLine.UnrecordedDays == 5, "recording missing attendance updates period draft");
        var partial = await db.Set<Attendance>().SingleAsync(x => x.WorkerId == worker.Id && x.Date == start.AddDays(2));
        await attendance.Correct(new EditAttendanceViewModel { Id = partial.Id, OriginalRowVersion = Convert.ToBase64String(partial.Version),
            RequestKey = Guid.NewGuid(), Status = AttendanceStatus.Present, Reason = "period partial day correction" });
        Check(periodLine.Net == 1450 && periodLine.PartialDays == 0 && periodLine.PresentDays == 4, "period correction refreshes fractions and totals");
        await Reject(() => payroll.GeneratePeriod(end, end.AddDays(2)), "period rejects overlapping endpoints");
        await payroll.FinalizePayroll(periodId);
        await Reject(() => attendance.Create(new RecordAttendanceViewModel { WorkerId = worker.Id, Date = start.AddDays(4), AttendanceStatus = AttendanceStatus.Present }), "period approval locks missing attendance");
    }
}


