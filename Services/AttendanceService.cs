using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;

namespace PlasticFactoryManagement.Services;
public class AttendanceService(ApplicationDbContext db, PostingService posting, PayrollService payroll)
{
    private static decimal ValidateValues(AttendanceStatus status, decimal dayFraction, decimal overtimeHours, int lateMinutes = 0, decimal deduction = 0)
    {
        Rules.Require(lateMinutes is >= 0 and <= 1440 && deduction >= 0 && decimal.Round(deduction, 2) == deduction, "التأخير من صفر إلى ٢٤ ساعة والخصم مبلغ موجب بحد أقصى منزلتين عشريتين");
        Rules.Require(Enum.IsDefined(status) && overtimeHours >= 0 && overtimeHours <= 24 && decimal.Round(overtimeHours, 3) == overtimeHours, "بيانات الحضور غير صحيحة؛ الإضافي من صفر إلى ٢٤ ساعة وبحد أقصى ثلاث منازل عشرية");
        var fraction = status is AttendanceStatus.Present or AttendanceStatus.PaidLeave or AttendanceStatus.Holiday ? 1 : status is AttendanceStatus.Absent or AttendanceStatus.UnpaidLeave ? 0 : dayFraction;
        Rules.Require(fraction >= 0 && fraction <= 1 && decimal.Round(fraction, 3) == fraction
            && (status != AttendanceStatus.PartialDay || fraction > 0 && fraction < 1), "نسبة اليوم الجزئي يجب أن تكون بين صفر وواحد وبحد أقصى ثلاث منازل عشرية");
        return fraction;
    }

    public Task<int> Correct(EditAttendanceViewModel input) => posting.Idempotent(input.RequestKey, "AttendanceCorrection",
        new { input.Id, input.OriginalRowVersion, input.Status, input.DayFraction, input.OvertimeHours, input.Notes, input.Reason }, async () =>
        {
            Rules.Require(!string.IsNullOrWhiteSpace(input.Reason) && input.Reason.Length <= 1000, "سجل سبب تصحيح الحضور (حتى ١٠٠٠ حرف)");
            var attendance = await db.Set<Attendance>().SingleOrDefaultAsync(x => x.Id == input.Id)
                ?? throw new BusinessException("سجل الحضور غير موجود");
            Rules.Require(!await db.Set<PayrollLine>().AnyAsync(x => x.WorkerId == attendance.WorkerId && x.Payroll.Status != PayrollStatus.Draft
                && x.Payroll.Start <= attendance.Date && x.Payroll.End >= attendance.Date), "لا يمكن تصحيح حضور مرتبط بأجور معتمدة أو مدفوعة");
            var fraction = ValidateValues(input.Status, input.DayFraction, input.OvertimeHours, attendance.LateMinutes, attendance.Deduction);
            var notes = input.Notes ?? "";
            Rules.Require(attendance.Status != input.Status || attendance.DayFraction != fraction || attendance.OvertimeHours != input.OvertimeHours || attendance.Notes != notes, "لم تتغير بيانات الحضور");
            RowVersionGuard.Apply(db, attendance, input.OriginalRowVersion);
            var correction = new AttendanceCorrection
            {
                Attendance = attendance, PreviousStatus = attendance.Status, NewStatus = input.Status,
                PreviousDayFraction = attendance.DayFraction, NewDayFraction = fraction,
                PreviousOvertimeHours = attendance.OvertimeHours, NewOvertimeHours = input.OvertimeHours,
                PreviousNotes = attendance.Notes, NewNotes = notes, Reason = input.Reason.Trim()
            };
            attendance.Status = input.Status;
            attendance.DayFraction = fraction;
            attendance.OvertimeHours = input.OvertimeHours;
            attendance.Notes = notes;
            db.Add(correction);
            await payroll.RecalculateAttendance(attendance, correction);
            await db.SaveChangesAsync();
            return correction.Id;
        });

    public Task<int> Create(RecordAttendanceViewModel f) => posting.Atomic(async () =>
    {
        await AddValidated(f);
        return 0;
    });

    public Task<int> CreateDay(DailyAttendanceViewModel input) => posting.Atomic(async () =>
    {
        var rows = input.Rows.Where(x => x.Status.HasValue).ToList();
        Rules.Require(rows.Count > 0, "حدد حالة عامل واحد على الأقل قبل الحفظ");
        Rules.Require(rows.Select(x => x.WorkerId).Distinct().Count() == rows.Count, "العامل مكرر في القائمة");
        var expected = await db.Set<Worker>().Where(x => x.IsActive && x.StartDate <= input.Date
            && !db.Set<Attendance>().Any(a => a.WorkerId == x.Id && a.Date == input.Date)
            && !db.Set<PayrollLine>().Any(p => p.WorkerId == x.Id && p.Payroll.Status != PayrollStatus.Draft && p.Payroll.Start <= input.Date && p.Payroll.End >= input.Date))
            .Select(x => x.Id).ToListAsync();
        Rules.Require(rows.All(x => expected.Contains(x.WorkerId)), "تغيرت قائمة الحضور؛ حدّث الصفحة وراجع العمال غير المسجلين");
        foreach (var row in rows)
            await AddValidated(new RecordAttendanceViewModel { WorkerId = row.WorkerId, Date = input.Date, AttendanceStatus = row.Status!.Value, DayFraction = row.DayFraction, OvertimeHours = row.OvertimeHours ?? 0,
                LateMinutes = row.LateTotalMinutes, Deduction = row.Deduction ?? 0, Shift = row.Shift ?? "", Notes = row.Notes ?? "" });
        return rows.Count;
    });

    private async Task AddValidated(RecordAttendanceViewModel f)
    {
        var worker = await db.Set<Worker>().SingleOrDefaultAsync(x => x.Id == f.WorkerId && x.IsActive);
        Rules.Require(worker != null && f.Date >= worker.StartDate, "اختر عاملاً نشطاً وتاريخاً بعد بداية العمل");
        Rules.Require(!await db.Set<PayrollLine>().AnyAsync(x => x.WorkerId == f.WorkerId && x.Payroll.Status != PayrollStatus.Draft && x.Payroll.Start <= f.Date && x.Payroll.End >= f.Date), "الحضور مرتبط بأجور معتمدة");
        var fraction = ValidateValues(f.AttendanceStatus, f.DayFraction, f.OvertimeHours, f.LateMinutes, f.Deduction);
        Rules.Require(!await db.Set<Attendance>().AnyAsync(x => x.WorkerId == f.WorkerId && x.Date == f.Date), "تم تسجيل حضور هذا اليوم بالفعل");
        var attendance = new Attendance { WorkerId = f.WorkerId, Date = f.Date, Status = f.AttendanceStatus, DayFraction = fraction, OvertimeHours = f.OvertimeHours, Notes = f.Notes ?? "",
            LateMinutes = f.LateMinutes, Deduction = f.Deduction, Shift = string.IsNullOrWhiteSpace(f.Shift) ? worker!.Shift : f.Shift.Trim() };
        db.Add(attendance);
        await db.SaveChangesAsync();
        await payroll.RecalculateAttendance(attendance, null);
    }
}
