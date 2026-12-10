using System.Security.Claims;
using LearningPlatform.Services.Interfaces;
using LearningPlatform.ViewModels.Teacher;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LearningPlatform.Areas.Teacher.Controllers;

[Area("Teacher")]
[Authorize(Roles = "Teacher")]
public class CoursesController : Controller
{
    private readonly ITeacherCourseService _courseService;

    public CoursesController(ITeacherCourseService courseService) => _courseService = courseService;

    [HttpGet]
    public async Task<IActionResult> Index(string status = "All")
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        return View(await _courseService.GetCoursesAsync(userId, status));
    }

    [HttpGet]
    public async Task<IActionResult> Manage(int id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var model = await _courseService.GetCourseManageAsync(userId, id);
        if (model is null) return NotFound();
        return View(model);
    }

    [HttpGet]
    public IActionResult Create() => View(new CourseBasicsFormViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CourseBasicsFormViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var res = await _courseService.CreateCourseAsync(userId, model);
        if (!res.Succeeded || !res.CreatedId.HasValue)
        {
            ModelState.AddModelError(string.Empty, res.ErrorMessage ?? "Could not create course.");
            return View(model);
        }

        TempData["AlertType"] = "success";
        TempData["AlertTitle"] = "Course draft created";
        TempData["AlertMessage"] = $"\"{model.Name}\" saved. Build your modules and lessons next.";
        return RedirectToAction(nameof(Curriculum), new { id = res.CreatedId.Value });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var model = await _courseService.GetEditCourseAsync(userId, id);
        if (model is null) return NotFound();
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(CourseBasicsFormViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var res = await _courseService.UpdateCourseAsync(userId, model);
        if (!res.Succeeded)
        {
            ModelState.AddModelError(string.Empty, res.ErrorMessage ?? "Could not update course.");
            return View(model);
        }

        TempData["AlertType"] = "success";
        TempData["AlertTitle"] = "Course updated";
        TempData["AlertMessage"] = "Course basics saved.";
        return RedirectToAction(nameof(Manage), new { id = model.CourseId });
    }

    [HttpGet]
    public async Task<IActionResult> Curriculum(int id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var model = await _courseService.GetCurriculumAsync(userId, id);
        if (model is null) return NotFound();
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddModule([Bind(Prefix = "NewModule")] AddModuleInputViewModel model)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        if (!ModelState.IsValid)
        {
            var curriculum = await _courseService.GetCurriculumAsync(userId, model.CourseId);
            if (curriculum is null) return NotFound();
            curriculum.NewModule = model;
            return View(nameof(Curriculum), curriculum);
        }

        var res = await _courseService.AddModuleAsync(userId, model);
        if (!res.Succeeded)
        {
            ModelState.AddModelError(string.Empty, res.ErrorMessage ?? "Could not add module.");
            var curriculum = await _courseService.GetCurriculumAsync(userId, model.CourseId);
            if (curriculum is null) return NotFound();
            curriculum.NewModule = model;
            return View(nameof(Curriculum), curriculum);
        }

        TempData["AlertType"] = "success";
        TempData["AlertTitle"] = "Module added";
        TempData["AlertMessage"] = $"Module \"{model.Name}\" has been added to your curriculum.";
        return RedirectToAction(nameof(Curriculum), new { id = model.CourseId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteModule(int moduleId, int courseId)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var res = await _courseService.DeleteModuleAsync(userId, moduleId);
        TempData["AlertType"] = res.Succeeded ? "success" : "danger";
        TempData["AlertTitle"] = res.Succeeded ? "Module deleted" : "Could not delete module";
        TempData["AlertMessage"] = res.Succeeded
            ? "The module has been removed from your curriculum."
            : (res.ErrorMessage ?? "Could not delete module.");
        return RedirectToAction(nameof(Curriculum), new { id = res.CreatedId ?? courseId });
    }

    [HttpGet]
    public async Task<IActionResult> PricingApproval(int id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var model = await _courseService.GetPricingApprovalAsync(userId, id);
        if (model is null) return NotFound();
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PricingApproval(CoursePricingApprovalViewModel model)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        if (!model.AcknowledgementAccepted)
        {
            ModelState.AddModelError(nameof(model.AcknowledgementAccepted), "You must accept the teacher compliance acknowledgement.");
        }

        if (!ModelState.IsValid)
        {
            var reloaded = await _courseService.GetPricingApprovalAsync(userId, model.CourseId);
            if (reloaded is not null)
            {
                reloaded.AcknowledgementAccepted = model.AcknowledgementAccepted;
                return View(reloaded);
            }
            return View(model);
        }

        var res = await _courseService.SubmitPricingApprovalAsync(userId, model);
        if (!res.Succeeded)
        {
            ModelState.AddModelError(string.Empty, res.ErrorMessage ?? "Could not submit for approval.");
            return View(model);
        }

        TempData["AlertType"] = "success";
        TempData["AlertTitle"] = "Submitted for Admin approval";
        TempData["AlertMessage"] = $"\"{model.CourseName}\" has been submitted to the Paid Course Approval Queue.";
        return RedirectToAction(nameof(Manage), new { id = model.CourseId });
    }
}
