using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;
using PlasticFactoryManagement.Models;
using PlasticFactoryManagement.ViewModels;

namespace PlasticFactoryManagement.Services;
public class PayrollService(ApplicationDbContext db, PostingService posting, TreasuryService treasury, JournalPostingService journal, PeriodGuard periods)
{
    public Task<int> GeneratePeriod(DateOnly start, DateOnly end, int weeklyWorkingDays = 6) => posting.Atomic(async () =>
    {
        Rules.Require(end >= start, "تاريخ النهاية يجب أن يكون بعد تاريخ البداية أو مساوياً له");
        Rules.Require(weeklyWorkingDays == 6, "أجر اليوم يحسب بقسمة الأجر الأسبوعي على ٦");
        Rules.Require(!await db.Set<Payroll>().AnyAsync(x => x.Start <= end && x.End >= start), "فترة الأجور تتداخل مع فترة مسجلة");
        var workers = await db.Set<Worker>().Where(x => x.StartDate <= end && (x.IsActive
            || db.Set<Attendance>().Any(a => a.WorkerId == x.Id && a.Date >= start && a.Date <= end))).ToListAsync();
        Rules.Require(workers.Count > 0, "لا يوجد عمال للفترة");
        var period = new Payroll { Number = await posting.Number("PAY", start), Start = start, End = end,
            WorkingDays = weeklyWorkingDays, UsesAttendancePeriod = true };
        db.Add(period);
        foreach (var worker in workers)
        {
            var firstDay = worker.StartDate > start ? worker.StartDate : start;
            var days = await db.Set<Attendance>().Where(x => x.WorkerId == worker.Id && x.Date >= firstDay && x.Date <= end).ToListAsync();
            var line = new PayrollLine { WorkerId = worker.Id, DailyWage = decimal.Round(worker.WeeklyWage / weeklyWorkingDays, 6), OvertimeRate = worker.OvertimeRate };
            SetPeriodAttendance(line, days, end.DayNumber - firstDay.DayNumber + 1);
            line.Overtime = Rules.Money(days.Sum(x => x.OvertimeHours) * line.OvertimeRate);
            var advances = await db.Set<WorkerAdvance>().Where(x => x.Correction == null && x.WorkerId == worker.Id && x.Date <= end).SumAsync(x => x.Amount - x.DeductedAmount);
            line.AdvanceDeduction = Math.Min(advances, Math.Max(0, line.BaseWage - line.AbsenceDeduction + line.Overtime));
            line.Net = line.BaseWage - line.AbsenceDeduction + line.Overtime - line.AdvanceDeduction;
            period.Lines.Add(line);
        }
        await db.SaveChangesAsync();
        return period.Id;
    });

    private static void SetPeriodAttendance(PayrollLine line, List<Attendance> days, int periodDays)
    {
        line.PresentDays = days.Count(x => x.Status is AttendanceStatus.Present or AttendanceStatus.PaidLeave or AttendanceStatus.Holiday);
        line.PartialDays = days.Count(x => x.Status == AttendanceStatus.PartialDay);
        line.UnrecordedDays = periodDays - days.Count;
        line.AbsentDays = days.Count(x => x.Status is AttendanceStatus.Absent or AttendanceStatus.UnpaidLeave) + line.UnrecordedDays;
        line.PaidDayFraction = days.Sum(x => x.DayFraction);
        line.BaseWage = Rules.Money(line.DailyWage * periodDays);
        line.AbsenceDeduction = line.BaseWage - Rules.Money(line.DailyWage * line.PaidDayFraction) + Rules.Money(days.Sum(x => x.Deduction));
    }

    public Task<int> Generate(DateOnly start, int workingDays) => posting.Atomic(async () =>
    {
        Rules.Require(workingDays is >= 1 and <= 7, "عدد أيام العمل من ١ إلى ٧");
        var end = start.AddDays(6);
        Rules.Require(!await db.Set<Payroll>().AnyAsync(x => x.Start <= end && x.End >= start), "فترة الأجور تتداخل مع فترة مسجلة");
        var workers = await db.Set<Worker>().Where(x => x.IsActive && x.StartDate <= end).ToListAsync();
        Rules.Require(workers.Count > 0, "لا يوجد عمال للفترة");
        var p = new Payroll
        {
            Number = await posting.Number("PAY", start),
            Start = start,
            End = end,
            WorkingDays = workingDays
        };
        db.Add(p);
        foreach (var w in workers)
        {
            var days = await db.Set<Attendance>().Where(x => x.WorkerId == w.Id && x.Date >= start && x.Date <= end).ToListAsync();
            Rules.Require(days.Count == workingDays, "يجب تسجيل أيام العمل المطلوبة لكل عامل قبل حساب الأجور: " + w.Name);
            var baseWage = w.WeeklyWage;
            var deduction = Rules.Money(baseWage / workingDays * days.Sum(x => 1 - x.DayFraction)) + Rules.Money(days.Sum(x => x.Deduction));
            var overtime = Rules.Money(days.Sum(x => x.OvertimeHours) * w.OvertimeRate);
            var advances = await db.Set<WorkerAdvance>().Where(x => x.Correction == null && x.WorkerId == w.Id && x.Date <= end).SumAsync(x => x.Amount - x.DeductedAmount);
            var advance = Math.Min(advances, Math.Max(0, baseWage - deduction + overtime));
            p.Lines.Add(new PayrollLine { WorkerId = w.Id, BaseWage = baseWage, OvertimeRate = w.OvertimeRate, AbsenceDeduction = deduction, Overtime = overtime, AdvanceDeduction = advance, Net = baseWage - deduction + overtime - advance });
        }

        await db.SaveChangesAsync();
        return p.Id;
    });
    // Called inside the attendance correction's transaction; do not open a nested transaction.
    internal async Task RecalculateAttendance(Attendance attendance, AttendanceCorrection? correction)
    {
        var lines = await db.Set<PayrollLine>().Include(x => x.Payroll).Where(x => x.WorkerId == attendance.WorkerId
            && x.Payroll.Status == PayrollStatus.Draft && x.Payroll.Start <= attendance.Date && x.Payroll.End >= attendance.Date).ToListAsync();
        foreach (var line in lines)
        {
            var period = line.Payroll;
            Rules.Require(period.WorkingDays is >= 1 and <= 7, "راجع عدد أيام العمل في مسودة الأجور");
            var days = await db.Set<Attendance>().Where(x => x.WorkerId == attendance.WorkerId && x.Date >= period.Start && x.Date <= period.End).ToListAsync();
            var previousAbsence = line.AbsenceDeduction;
            decimal absence;
            if (period.UsesAttendancePeriod)
            {
                var periodDays = line.PresentDays + line.AbsentDays + line.PartialDays;
                SetPeriodAttendance(line, days, periodDays);
                absence = line.AbsenceDeduction;
            }
            else
            {
                Rules.Require(days.Count == period.WorkingDays, "راجع عدد أيام الحضور المسجلة للفترة قبل التصحيح");
                absence = Rules.Money(line.BaseWage / period.WorkingDays * days.Sum(x => 1 - x.DayFraction)) + Rules.Money(days.Sum(x => x.Deduction));
            }
            var newHours = days.Sum(x => x.OvertimeHours);
            // Preserve the saved amount when only status/notes change. Older drafts did not
            // snapshot the rate; do not silently reprice their already-recorded overtime.
            var overtime = correction != null && correction.PreviousOvertimeHours == correction.NewOvertimeHours
                ? line.Overtime : Rules.Money(newHours * line.OvertimeRate);
            var advances = await db.Set<WorkerAdvance>().Where(x => x.Correction == null && x.WorkerId == line.WorkerId && x.Date <= period.End).SumAsync(x => x.Amount - x.DeductedAmount);
            var advance = Math.Min(advances, Math.Max(0, line.BaseWage - absence + overtime));
            var net = line.BaseWage - absence + overtime - advance + line.Adjustment;
            Rules.Require(net >= 0, "التصحيح يجعل صافي الأجر سالباً. راجع التعديل اليدوي في المسودة أولاً.");
            if (correction != null) correction.PayrollChanges.Add(new PayrollAttendanceCorrection
            {
                PayrollLine = line, PreviousAbsenceDeduction = previousAbsence, NewAbsenceDeduction = absence,
                PreviousOvertime = line.Overtime, NewOvertime = overtime,
                PreviousAdvanceDeduction = line.AdvanceDeduction, NewAdvanceDeduction = advance,
                PreviousNet = line.Net, NewNet = net
            });
            line.AbsenceDeduction = absence;
            line.Overtime = overtime;
            line.AdvanceDeduction = advance;
            line.Net = net;
            db.Entry(line).Property(x => x.UpdatedAt).IsModified = true;
            db.Entry(period).Property(x => x.UpdatedAt).IsModified = true;
        }
    }

    public Task<int> Adjust(int lineId, decimal amount, string reason) => posting.Atomic(async () =>
    {
        var l = await db.Set<PayrollLine>().Include(x => x.Payroll).SingleAsync(x => x.Id == lineId);
        Rules.Require(l.Payroll.Status == PayrollStatus.Draft && !string.IsNullOrWhiteSpace(reason) && Math.Abs(amount) <= 999999999 && Rules.Money(amount) == amount, "التعديل يحتاج مسودة وسبباً ومبلغاً صحيحاً");
        Rules.Require(l.BaseWage - l.AbsenceDeduction + l.Overtime - l.AdvanceDeduction + amount >= 0, "صافي الأجر لا يمكن أن يكون سالباً");
        l.Adjustment = amount;
        l.AdjustmentReason = reason;
        l.Net = l.BaseWage - l.AbsenceDeduction + l.Overtime - l.AdvanceDeduction + amount;
        return l.PayrollId;
    });
    public Task<int> FinalizePayroll(int id) => ChangeState(id, PayrollStatus.Draft);
    public Task<int> MarkPaid(int id, int? cashAccountId = null, bool applyFee = false) => ChangeState(id, PayrollStatus.Finalized, cashAccountId, applyFee);
    private Task<int> ChangeState(int id, PayrollStatus expected, int? cashAccountId = null, bool applyFee = false) => posting.Atomic(async () =>
    {
        var p = await db.Set<Payroll>().Include(x => x.Lines).SingleAsync(x => x.Id == id);
        Rules.Require(p.Status == expected, "تغيرت حالة كشف الأجور؛ أعد فتحه قبل تنفيذ الإجراء");
        await periods.Require(BusinessClock.Today); // TASK-052: finalizing (accrual) and paying post at today's date
        if (p.Status == PayrollStatus.Draft)
        {
            foreach (var l in p.Lines)
            {
                var remaining = l.AdvanceDeduction;
                var advances = await db.Set<WorkerAdvance>().Where(x => x.Correction == null && x.WorkerId == l.WorkerId && x.Date <= p.End && x.Amount > x.DeductedAmount).OrderBy(x => x.Date).ThenBy(x => x.Id).ToListAsync();
                foreach (var a in advances)
                {
                    var take = Math.Min(remaining, a.Amount - a.DeductedAmount);
                    if (take == 0)
                        continue;
                    a.DeductedAmount += take;
                    remaining -= take;
                    db.Add(new AdvanceDeduction { PayrollLine = l, WorkerAdvance = a, Amount = take });
                }

                Rules.Require(remaining == 0, "تغيرت السلف؛ راجع مسودة الأجور");
            }

            p.Status = PayrollStatus.Finalized;
            await journal.PostPayrollAccrual(p, BusinessClock.Today);
        }
        else
        {
            // One salary movement for the whole sheet from the chosen paying account.
            var account = await treasury.ResolveAny(cashAccountId);
            var net = p.Lines.Sum(x => x.Net);
            p.PaidDate = BusinessClock.Today;
            p.PaidFromAccountId = account.Id;
            CashTransaction? movement = null;
            if (net != 0)
                movement = treasury.Post(account, new CashTransaction { Date = p.PaidDate.Value, Amount = -net, Kind = CashTransactionKind.SalaryPayment, Payroll = p, Description = "صرف أجور " + p.Number });
            await journal.PostPayrollPayment(p, account, p.PaidDate.Value);
            if (movement != null) await treasury.ApplyFee(account, movement, applyFee); // TASK-059
            p.Status = PayrollStatus.Paid;
        }
        return id;
    });
}

