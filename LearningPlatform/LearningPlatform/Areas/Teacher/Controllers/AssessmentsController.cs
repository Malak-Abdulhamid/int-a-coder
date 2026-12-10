using System.Security.Claims;
using LearningPlatform.Services.Interfaces;
using LearningPlatform.ViewModels.Teacher;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LearningPlatform.Areas.Teacher.Controllers;

[Area("Teacher")]
[Authorize(Roles = "Teacher")]
public class AssessmentsController : Controller
{
    private readonly ITeacherContentService _contentService;

    public AssessmentsController(ITeacherContentService contentService) => _contentService = contentService;

    [HttpGet]
    public async Task<IActionResult> QuizBuilder(int? quizId = null, string quizType = "Module", int parentId = 0)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var model = await _contentService.GetQuizBuilderAsync(userId, quizId, quizType, parentId);
        if (model is null) return NotFound();
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> QuizBuilder(QuizBuilderViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var res = await _contentService.SaveQuizAsync(userId, model);
        if (!res.Succeeded)
        {
            ModelState.AddModelError(string.Empty, res.ErrorMessage ?? "Could not save quiz.");
            return View(model);
        }

        TempData["AlertType"] = "success";
        TempData["AlertTitle"] = "Quiz saved";
        TempData["AlertMessage"] = $"\"{model.Title}\" has been saved.";
        return RedirectToAction("Curriculum", "Courses", new { area = "Teacher", id = res.CreatedId ?? model.CourseId });
    }

    [HttpGet]
    public async Task<IActionResult> AssignmentEditor(int? assignmentId = null, int lessonId = 0)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var model = await _contentService.GetAssignmentEditorAsync(userId, assignmentId, lessonId);
        if (model is null) return NotFound();
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AssignmentEditor(AssignmentEditorViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var res = await _contentService.SaveAssignmentAsync(userId, model);
        if (!res.Succeeded)
        {
            ModelState.AddModelError(string.Empty, res.ErrorMessage ?? "Could not save assignment.");
            return View(model);
        }

        TempData["AlertType"] = "success";
        TempData["AlertTitle"] = "Assignment saved";
        TempData["AlertMessage"] = $"\"{model.Title}\" has been saved.";
        return RedirectToAction("Curriculum", "Courses", new { area = "Teacher", id = res.CreatedId ?? model.CourseId });
    }
}
