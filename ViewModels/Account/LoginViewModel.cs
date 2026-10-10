using System.ComponentModel.DataAnnotations;
using PlasticFactoryManagement.Models;

namespace PlasticFactoryManagement.ViewModels.Account;
public class LoginViewModel
{
    [Required(ErrorMessage = "أدخل البريد الإلكتروني")]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "أدخل كلمة المرور"), DataType(DataType.Password)]
    public string Password { get; set; } = "";
}
