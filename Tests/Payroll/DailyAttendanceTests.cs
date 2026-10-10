using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;
using PlasticFactoryManagement.Services;

namespace PlasticFactoryManagement.Tests.Payroll;

public static class DailyAttendanceTests
{
    public static async Task Run(ApplicationDbContext db, IServiceProvider services, DateOnly weekStart,
        Action<bool, string> check, Func<Func<Task>, string, Task> reject)
    {
        var service = services.GetRequiredService<AttendanceService>();
        var existingWorker = await db.Set<Worker>().SingleAsync();
        var date = weekStart.AddDays(7);
        var newWorker = new Worker { Name = "Daily roster worker", StartDate = date, WeeklyWage = 1800 };
        db.Add(newWorker);
        await db.SaveChangesAsync();
        var roster = new DailyAttendanceViewModel
        {
            Date = date,
            Rows = [new() { WorkerId = existingWorker.Id, Status = AttendanceStatus.Present },
                new() { WorkerId = newWorker.Id, Status = AttendanceStatus.Present, OvertimeHours = 25 }]
        };
        await reject(() => service.CreateDay(roster), "daily attendance rejects invalid later row");
        check(!await db.Set<Attendance>().AnyAsync(x => x.Date == date), "daily attendance rolls back the whole roster");
        roster.Rows[1].OvertimeHours = 2;
        roster.Rows[1].Status = AttendanceStatus.PartialDay;
        roster.Rows[1].DayFraction = .5m;
        await service.CreateDay(roster);
        check(await db.Set<Attendance>().CountAsync(x => x.Date == date) == 2, "daily attendance saves every worker together");
        check(await db.Set<Attendance>().AnyAsync(x => x.WorkerId == newWorker.Id && x.DayFraction == .5m && x.OvertimeHours == 2), "daily attendance preserves partial day and overtime");
        await reject(() => service.CreateDay(roster), "daily attendance replay cannot duplicate records");
        await reject(() => service.CreateDay(new DailyAttendanceViewModel
        {
            Date = weekStart.AddDays(6),
            Rows = [new() { WorkerId = existingWorker.Id, Status = AttendanceStatus.Present }]
        }), "daily roster cannot add attendance to finalized payroll");
        var next = date.AddDays(1);
        await service.Create(new RecordAttendanceViewModel { Date = next, WorkerId = existingWorker.Id, AttendanceStatus = AttendanceStatus.Absent });
        await service.CreateDay(new DailyAttendanceViewModel { Date = next, Rows = [new() { WorkerId = newWorker.Id, Status = AttendanceStatus.Present }] });
        check(await db.Set<Attendance>().CountAsync(x => x.Date == next) == 2 && await db.Set<Attendance>().AnyAsync(x => x.Date == next && x.WorkerId == existingWorker.Id && x.Status == AttendanceStatus.Absent), "daily roster preserves previously recorded workers");
    }
}
