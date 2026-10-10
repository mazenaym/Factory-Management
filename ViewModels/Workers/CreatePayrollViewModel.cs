using System.ComponentModel.DataAnnotations;

namespace PlasticFactoryManagement.ViewModels.Workers;
public class CreatePayrollViewModel
{
    public DateOnly Date { get; set; } = BusinessClock.Today;
    public DateOnly EndDate { get; set; } = BusinessClock.Today;

    [Range(6, 6, ErrorMessage = "القيمة يجب أن تكون بين {1} و{2}")]
    public int WorkingDays { get; set; } = 6;
}

