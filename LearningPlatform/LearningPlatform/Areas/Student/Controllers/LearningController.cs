using System.Security.Claims;
using LearningPlatform.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LearningPlatform.Areas.Student.Controllers;

[Area("Student")]
[Authorize(Roles = "Student")]
public class LearningController : Controller
{
    private readonly IStudentLearningService _learningService;

    public LearningController(IStudentLearningService learningService)
    {
        _learningService = learningService;
    }

    [HttpGet("/Student/Learning/Module/{moduleId:int}")]
    [HttpGet("/Student/Learning/Module")]
    public async Task<IActionResult> Module(int moduleId)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var res = await _learningService.GetModuleOverviewAsync(userId, moduleId);
        if (res.NotFound) return NotFound();
        if (!res.Allowed)
        {
            TempData["AlertType"] = "warning";
            TempData["AlertTitle"] = "Access restricted";
            TempData["AlertMessage"] = res.DenialReason ?? "Enroll in this module first.";
            return RedirectToAction("Index", "Courses", new { area = "Student" });
        }

        return View(res.Model);
    }

    [HttpGet("/Student/Learning/Lesson/{lessonId:int}")]
    [HttpGet("/Student/Learning/Lesson")]
    public async Task<IActionResult> Lesson(int lessonId)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var res = await _learningService.GetLessonPlayerAsync(userId, lessonId);
        if (res.NotFound) return NotFound();
        if (!res.Allowed)
        {
            TempData["AlertType"] = "warning";
            TempData["AlertTitle"] = "Lesson locked";
            TempData["AlertMessage"] = res.DenialReason ?? "Complete the previous lesson first.";
            return RedirectToAction("Index", "Courses", new { area = "Student" });
        }

        return View(res.Model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkVideoStarted(int lessonId, string? videoId)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var result = await _learningService.MarkVideoStartedAsync(userId, lessonId);
        if (!result.Succeeded)
            return BadRequest(new { success = false, unlocked = false, error = result.ErrorMessage });

        return Json(new { success = true, unlocked = true, lessonId, videoId });
    }
}
