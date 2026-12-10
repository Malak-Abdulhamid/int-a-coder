using System.Security.Claims;
using LearningPlatform.Services.Interfaces;
using LearningPlatform.ViewModels.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LearningPlatform.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class SettingsController : Controller
{
    private readonly IAdminFinanceAndSystemService _service;

    public SettingsController(IAdminFinanceAndSystemService service) => _service = service;

    [HttpGet]
    public async Task<IActionResult> Index() => View(await _service.GetSettingsAsync());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(AdminSettingsViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var adminUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        await _service.UpdateSettingsAsync(adminUserId, model);
        TempData["AlertType"] = "success";
        TempData["AlertTitle"] = "Platform settings saved";
        TempData["AlertMessage"] = "Updated policy configuration recorded and audited.";
        return RedirectToAction(nameof(Index));
    }
}
