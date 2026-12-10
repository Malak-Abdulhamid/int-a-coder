using System.Security.Claims;
using LearningPlatform.Services.Interfaces;
using LearningPlatform.ViewModels.Student;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LearningPlatform.Areas.Student.Controllers;

[Area("Student")]
[Authorize(Roles = "Student")]
public class ComplaintsController : Controller
{
    private readonly IStudentActivityService _activityService;

    public ComplaintsController(IStudentActivityService activityService) => _activityService = activityService;

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        return View(await _activityService.GetComplaintFormAsync(userId));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(StudentComplaintFormViewModel model)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        if (!ModelState.IsValid)
        {
            var lookups = await _activityService.GetComplaintFormAsync(userId);
            model.AvailableTeachers = lookups.AvailableTeachers;
            model.AvailableAssistants = lookups.AvailableAssistants;
            model.PreviousComplaints = lookups.PreviousComplaints;
            return View(model);
        }

        var res = await _activityService.CreateComplaintAsync(userId, model);
        if (!res.Succeeded)
        {
            ModelState.AddModelError(string.Empty, res.ErrorMessage ?? "Could not submit complaint.");
            return View(model);
        }

        TempData["AlertType"] = "success";
        TempData["AlertTitle"] = "Complaint submitted";
        TempData["AlertMessage"] = "Your ticket has been logged with status In Review.";
        return RedirectToAction(nameof(Create));
    }
}
