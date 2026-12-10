using System.Security.Claims;
using LearningPlatform.Services.Interfaces;
using LearningPlatform.ViewModels.Student;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LearningPlatform.Areas.Student.Controllers;

[Area("Student")]
[Authorize(Roles = "Student")]
public class ReviewsController : Controller
{
    private readonly IStudentActivityService _activityService;

    public ReviewsController(IStudentActivityService activityService) => _activityService = activityService;

    [HttpGet("/Student/Reviews/Write/{courseId:int}")]
    [HttpGet("/Student/Reviews/Write")]
    public async Task<IActionResult> Write(int courseId)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var model = await _activityService.GetReviewFormAsync(userId, courseId);
        if (model is null) return NotFound();
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Write(CourseReviewFormViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var res = await _activityService.SaveReviewAsync(userId, model);
        if (!res.Succeeded)
        {
            ModelState.AddModelError(string.Empty, res.ErrorMessage ?? "Could not save review.");
            return View(model);
        }

        TempData["AlertType"] = "success";
        TempData["AlertTitle"] = model.IsEditing ? "Review updated" : "Review submitted";
        TempData["AlertMessage"] = $"Thank you for sharing your feedback on {model.CourseName}.";
        return RedirectToAction("Index", "Courses", new { area = "Student" });
    }
}
