using LearningPlatform.ViewModels.Account;

namespace LearningPlatform.Services.Interfaces;

public record AuthResult(bool Succeeded, string? RedirectArea = null, IReadOnlyList<string>? Errors = null);

public interface IAccountService
{
    Task<AuthResult> LoginAsync(LoginViewModel model);
    Task<AuthResult> RegisterAsync(RegisterViewModel model);
    Task LogoutAsync();
}
