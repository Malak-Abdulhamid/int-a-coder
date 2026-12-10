using LearningPlatform.Services.Interfaces;
using LearningPlatform.ViewModels.Account;
using Microsoft.AspNetCore.Mvc;

namespace LearningPlatform.Controllers;

public class AccountController : Controller
{
    private readonly IAccountService _accountService;

    public AccountController(IAccountService accountService)
    {
        _accountService = accountService;
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var result = await _accountService.LoginAsync(model);
        if (!result.Succeeded)
        {
            foreach (var err in result.Errors ?? Array.Empty<string>())
                ModelState.AddModelError(string.Empty, err);
            return View(model);
        }

        if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
        {
            var isStudentReturn = model.ReturnUrl.StartsWith("/Student", StringComparison.OrdinalIgnoreCase);
            if (!isStudentReturn || string.Equals(result.RedirectArea, "Student", StringComparison.OrdinalIgnoreCase))
                return Redirect(model.ReturnUrl);
        }

        if (!string.IsNullOrEmpty(result.RedirectArea))
            return RedirectToAction("Index", "Dashboard", new { area = result.RedirectArea });

        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult Register(string? role = null)
    {
        var normalized = role?.Trim() switch
        {
            "Teacher" or "teacher" => "Teacher",
            "Guardian" or "guardian" => "Guardian",
            _ => "Student"
        };

        return View(new RegisterViewModel { Role = normalized });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var result = await _accountService.RegisterAsync(model);
        if (!result.Succeeded)
        {
            foreach (var err in result.Errors ?? Array.Empty<string>())
                ModelState.AddModelError(string.Empty, err);
            return View(model);
        }

        TempData["AlertType"] = "success";
        TempData["AlertTitle"] = $"{model.Role} account created";
        TempData["AlertMessage"] = $"Welcome, {model.FirstName} {model.SecondName}. Sign in to open your workspace.";

        return RedirectToAction(nameof(Login));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _accountService.LogoutAsync();
        TempData["AlertType"] = "info";
        TempData["AlertTitle"] = "Signed out";
        TempData["AlertMessage"] = "You have been signed out of int(a) coder.";
        return RedirectToAction("Index", "Home");
    }
}
