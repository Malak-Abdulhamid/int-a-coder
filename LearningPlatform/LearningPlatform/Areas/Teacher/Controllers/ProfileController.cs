using System.Security.Claims;
using LearningPlatform.Services.Interfaces;
using LearningPlatform.ViewModels.Teacher;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LearningPlatform.Areas.Teacher.Controllers;

[Area("Teacher")]
[Authorize(Roles = "Teacher")]
public class ProfileController : Controller
{
    private readonly ITeacherAnalyticsAndAccountService _service;

    public ProfileController(ITeacherAnalyticsAndAccountService service) => _service = service;

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var model = await _service.GetProfileAsync(userId);
        if (model is null) return NotFound();
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(TeacherProfileViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var res = await _service.UpdateProfileAsync(userId, model);
        if (!res.Succeeded)
        {
            ModelState.AddModelError(string.Empty, res.ErrorMessage ?? "Could not update profile.");
            return View(model);
        }

        TempData["AlertType"] = "success";
        TempData["AlertTitle"] = "Profile saved";
        TempData["AlertMessage"] = "Your teacher profile has been updated.";
        return RedirectToAction(nameof(Index));
    }
}
