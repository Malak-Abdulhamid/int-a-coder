using System.Security.Claims;
using LearningPlatform.Services.Interfaces;
using LearningPlatform.ViewModels.Student;
using LearningPlatform.ViewModels.Teacher;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LearningPlatform.Areas.Teacher.Controllers;

[Area("Teacher")]
[Authorize(Roles = "Teacher")]
public class LessonsController : Controller
{
    private readonly ITeacherContentService _contentService;

    public LessonsController(ITeacherContentService contentService) => _contentService = contentService;

    [HttpGet]
    public async Task<IActionResult> Edit(int? id = null, int moduleId = 0)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var model = await _contentService.GetLessonEditorAsync(userId, id, moduleId);
        if (model is null) return NotFound();
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(LessonEditorViewModel model)
    {
        model.PreviewYouTubeVideoId = LessonPlayerViewModel.ExtractYouTubeVideoId(model.VideoUrl);
        if (!ModelState.IsValid) return View(model);

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var res = await _contentService.SaveLessonAsync(userId, model);
        if (!res.Succeeded)
        {
            ModelState.AddModelError(string.Empty, res.ErrorMessage ?? "Could not save lesson.");
            return View(model);
        }

        TempData["AlertType"] = "success";
        TempData["AlertTitle"] = "Lesson saved";
        TempData["AlertMessage"] = $"\"{model.Title}\" has been updated.";
        return RedirectToAction("Curriculum", "Courses", new { area = "Teacher", id = res.CreatedId ?? model.CourseId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int lessonId, int courseId)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var res = await _contentService.DeleteLessonAsync(userId, lessonId);
        TempData["AlertType"] = res.Succeeded ? "success" : "danger";
        TempData["AlertTitle"] = res.Succeeded ? "Lesson deleted" : "Could not delete lesson";
        TempData["AlertMessage"] = res.Succeeded
            ? "The lesson has been removed from your curriculum."
            : (res.ErrorMessage ?? "Could not delete lesson.");
        return RedirectToAction("Curriculum", "Courses", new { area = "Teacher", id = res.CreatedId ?? courseId });
    }
}
