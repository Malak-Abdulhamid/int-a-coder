using System.Security.Claims;
using LearningPlatform.Services.Interfaces;
using LearningPlatform.ViewModels.Student;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LearningPlatform.Areas.Student.Controllers;

[Area("Student")]
[Authorize(Roles = "Student")]
public class AssessmentsController : Controller
{
    private readonly IStudentAssessmentService _assessmentService;

    public AssessmentsController(IStudentAssessmentService assessmentService)
    {
        _assessmentService = assessmentService;
    }

    [HttpGet]
    public async Task<IActionResult> TakeQuiz(int quizId, string type = "Module")
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var res = await _assessmentService.GetTakeQuizAsync(userId, quizId, type);
        if (res.NotFound) return NotFound();
        if (!res.Allowed)
        {
            TempData["AlertType"] = "warning";
            TempData["AlertTitle"] = "Quiz unavailable";
            TempData["AlertMessage"] = res.DenialReason ?? "You cannot take this quiz right now.";
            return RedirectToAction("Index", "Courses", new { area = "Student" });
        }

        return View(res.Model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> TakeQuiz(TakeQuizViewModel model)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var res = await _assessmentService.SubmitQuizAsync(userId, model);
        if (!res.Succeeded || !res.CreatedId.HasValue)
        {
            TempData["AlertType"] = "error";
            TempData["AlertTitle"] = "Quiz submission failed";
            TempData["AlertMessage"] = res.ErrorMessage ?? "Could not submit your quiz.";
            return RedirectToAction("Index", "Courses", new { area = "Student" });
        }

        return RedirectToAction(nameof(QuizResult), new { attemptId = res.CreatedId.Value });
    }

    [HttpGet("/Student/Assessments/QuizResult/{attemptId:int}")]
    [HttpGet("/Student/Assessments/QuizResult")]
    public async Task<IActionResult> QuizResult(int attemptId)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var model = await _assessmentService.GetQuizResultAsync(userId, attemptId);
        if (model is null) return NotFound();
        return View(model);
    }

    [HttpGet("/Student/Assessments/Assignment/{assignmentId:int}")]
    [HttpGet("/Student/Assessments/Assignment")]
    public async Task<IActionResult> Assignment(int assignmentId)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var res = await _assessmentService.GetAssignmentAsync(userId, assignmentId);
        if (res.NotFound) return NotFound();
        if (!res.Allowed)
        {
            TempData["AlertType"] = "warning";
            TempData["AlertTitle"] = "Assignment locked";
            TempData["AlertMessage"] = res.DenialReason ?? "Start playing the lesson video first.";
            return RedirectToAction("Index", "Courses", new { area = "Student" });
        }

        return View(res.Model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Assignment(AssignmentSubmissionViewModel model)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        if (!ModelState.IsValid)
        {
            var reloaded = await _assessmentService.GetAssignmentAsync(userId, model.AssignmentId);
            if (reloaded.Model is not null)
            {
                reloaded.Model.SubmissionContentUrl = model.SubmissionContentUrl;
                return View(reloaded.Model);
            }
            return View(model);
        }

        var res = await _assessmentService.SubmitAssignmentAsync(userId, model);
        if (!res.Succeeded)
        {
            ModelState.AddModelError(string.Empty, res.ErrorMessage ?? "Could not submit assignment.");
            return View(model);
        }

        var updated = await _assessmentService.GetAssignmentAsync(userId, model.AssignmentId);
        ViewData["SubmissionSuccess"] = true;
        return View(updated.Model ?? model);
    }
}
