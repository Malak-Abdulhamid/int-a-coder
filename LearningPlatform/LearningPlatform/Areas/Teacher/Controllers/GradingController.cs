using System.Security.Claims;
using LearningPlatform.Services.Interfaces;
using LearningPlatform.ViewModels.Teacher;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LearningPlatform.Areas.Teacher.Controllers;

[Area("Teacher")]
[Authorize(Roles = "Teacher")]
public class GradingController : Controller
{
    private readonly ITeacherGradingService _gradingService;

    public GradingController(ITeacherGradingService gradingService) => _gradingService = gradingService;

    [HttpGet]
    public async Task<IActionResult> Assignments(string status = "All")
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        return View(await _gradingService.GetAssignmentSubmissionsAsync(userId, status));
    }

    [HttpGet("/Teacher/Grading/GradeAssignment/{submissionId:int}")]
    [HttpGet("/Teacher/Grading/GradeAssignment")]
    public async Task<IActionResult> GradeAssignment(int submissionId)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var model = await _gradingService.GetGradeAssignmentAsync(userId, submissionId);
        if (model is null) return NotFound();
        return View(model);
    }

    [HttpPost("/Teacher/Grading/GradeAssignment/{submissionId:int}")]
    [HttpPost("/Teacher/Grading/GradeAssignment")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> GradeAssignment(GradeAssignmentViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var res = await _gradingService.SaveAssignmentGradeAsync(userId, model);
        if (!res.Succeeded)
        {
            ModelState.AddModelError(string.Empty, res.ErrorMessage ?? "Could not save grade.");
            return View(model);
        }

        TempData["AlertType"] = "success";
        TempData["AlertTitle"] = "Assignment graded";
        TempData["AlertMessage"] = $"Saved {model.Grade:0.##}/{model.MaxGrade:0.##} for {model.StudentName}.";
        return RedirectToAction(nameof(Assignments));
    }

    [HttpGet("/Teacher/Grading/Quiz/{attemptId:int?}")]
    [HttpGet("/Teacher/Grading/Quiz")]
    public async Task<IActionResult> Quiz(int? attemptId = null)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var model = await _gradingService.GetManualQuizGradingAsync(userId, attemptId);
        if (model is null)
        {
            TempData["AlertType"] = "info";
            TempData["AlertTitle"] = "No pending written quizzes";
            TempData["AlertMessage"] = "All written quiz answers across your courses have been graded.";
            return RedirectToAction(nameof(Assignments));
        }

        return View(model);
    }

    [HttpPost("/Teacher/Grading/Quiz/{attemptId:int?}")]
    [HttpPost("/Teacher/Grading/Quiz")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Quiz(ManualQuizGradingViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var res = await _gradingService.SaveManualQuizGradeAsync(userId, model);
        if (!res.Succeeded)
        {
            ModelState.AddModelError(string.Empty, res.ErrorMessage ?? "Could not save manual grade.");
            return View(model);
        }

        TempData["AlertType"] = "success";
        TempData["AlertTitle"] = "Quiz graded";
        TempData["AlertMessage"] = $"Manual grading saved for {model.StudentName} and notifications sent.";
        return RedirectToAction(nameof(Assignments));
    }
}
