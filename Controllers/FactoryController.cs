using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using PlasticFactoryManagement.Models;
using PlasticFactoryManagement.ViewModels;

namespace PlasticFactoryManagement.Controllers;
public abstract class FactoryController : Controller
{
    protected async Task<bool> Attempt(Func<Task> action)
    {
        try
        {
            await action();
            TempData["Success"] = "تم الحفظ بنجاح";
            return true;
        }
        catch (Services.BusinessException e)
        {
            ModelState.AddModelError("", e.Message);
        }
        catch (Microsoft.EntityFrameworkCore.DbUpdateConcurrencyException)
        {
            ModelState.AddModelError("", Services.RowVersionGuard.ConflictMessage);
        }
        catch (Microsoft.EntityFrameworkCore.DbUpdateException e)
        {
            ModelState.AddModelError("", e.InnerException is Microsoft.Data.SqlClient.SqlException sql
                ? DatabaseMessage(sql.Number) : "تعذر الحفظ. حدّث الصفحة وراجع البيانات ثم حاول مجدداً.");
        }
        catch (Microsoft.Data.SqlClient.SqlException e)
        {
            ModelState.AddModelError("", DatabaseMessage(e.Number));
        }

        return false;
    }

    private static string DatabaseMessage(int number) => number switch
    {
        2601 or 2627 => "هذه البيانات مسجلة بالفعل. راجع السجل قبل إعادة الحفظ أو غيّر القيمة المكررة.",
        547 => "تعذر الحفظ لأن البيانات مرتبطة بسجل آخر أو تخالف شروط التسجيل. حدّث الصفحة وراجع الاختيارات.",
        515 => "هناك بيانات مطلوبة ناقصة. أكمل الحقول المطلوبة ثم حاول مجدداً.",
        1205 => "هناك عملية أخرى تعدّل نفس البيانات. حدّث الصفحة ثم حاول مجدداً.",
        -2 => "انتهت مهلة الاتصال بقاعدة البيانات. راجع السجل للتأكد من الحفظ قبل إعادة المحاولة.",
        _ => "تعذر الاتصال بقاعدة البيانات أو إتمام الحفظ. راجع السجل قبل إعادة المحاولة؛ إذا تكرر الخطأ تواصل مع مسؤول النظام."
    };
}
