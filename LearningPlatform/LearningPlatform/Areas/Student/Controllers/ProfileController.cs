using System.Security.Claims;
using LearningPlatform.Services.Interfaces;
using LearningPlatform.ViewModels.Student;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LearningPlatform.Areas.Student.Controllers;

[Area("Student")]
[Authorize(Roles = "Student")]
public class ProfileController : Controller
{
    private readonly IStudentActivityService _activityService;

    public ProfileController(IStudentActivityService activityService) => _activityService = activityService;

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var model = await _activityService.GetProfileAsync(userId);
        if (model is null) return NotFound();
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(StudentProfileViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var res = await _activityService.UpdateProfileAsync(userId, model);
        if (!res.Succeeded)
        {
            ModelState.AddModelError(string.Empty, res.ErrorMessage ?? "Could not update profile.");
            return View(model);
        }

        TempData["AlertType"] = "success";
        TempData["AlertTitle"] = "Profile saved";
        TempData["AlertMessage"] = "Your account details are up to date.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApproveGuardianLink(int guardianId)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var res = await _activityService.ApproveGuardianLinkAsync(userId, guardianId);
        TempData["AlertType"] = res.Succeeded ? "success" : "danger";
        TempData["AlertTitle"] = res.Succeeded ? "Guardian linked" : "Could not approve request";
        TempData["AlertMessage"] = res.Succeeded
            ? "The guardian can now monitor your academic progress and grades."
            : (res.ErrorMessage ?? "Request not found.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RejectGuardianLink(int guardianId)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var res = await _activityService.RejectGuardianLinkAsync(userId, guardianId);
        TempData["AlertType"] = res.Succeeded ? "info" : "danger";
        TempData["AlertTitle"] = res.Succeeded ? "Request declined" : "Could not decline request";
        TempData["AlertMessage"] = res.Succeeded
            ? "The guardian link request has been declined."
            : (res.ErrorMessage ?? "Request not found.");
        return RedirectToAction(nameof(Index));
    }
}
