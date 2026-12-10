using System.ComponentModel.DataAnnotations;

namespace LearningPlatform.ViewModels.Account;

public class LoginViewModel
{
    [Required(ErrorMessage = "Enter your username or email address.")]
    [Display(Name = "Username or email")]
    public string UsernameOrEmail { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter your password.")]
    [DataType(DataType.Password)]
    [Display(Name = "Password")]
    public string Password { get; set; } = string.Empty;

    [Display(Name = "Remember me")]
    public bool RememberMe { get; set; }

    public string? ReturnUrl { get; set; }
}
