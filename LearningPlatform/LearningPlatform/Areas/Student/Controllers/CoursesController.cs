using System.Security.Claims;
using LearningPlatform.Data;
using LearningPlatform.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LearningPlatform.Areas.Student.Controllers;

[Area("Student")]
[Authorize(Roles = "Student")]
public class CoursesController : Controller
{
    private readonly IStudentCourseService _courseService;
    private readonly ApplicationDbContext _db;

    public CoursesController(IStudentCourseService courseService, ApplicationDbContext db)
    {
        _courseService = courseService;
        _db = db;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? status = "All")
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var model = await _courseService.GetMyCoursesAsync(userId, status);
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Enroll(int? moduleId)
    {
        if (moduleId.HasValue)
        {
            var courseId = await _db.Modules.AsNoTracking()
                .Where(m => m.ModuleId == moduleId.Value)
                .Select(m => (int?)m.CourseId)
                .FirstOrDefaultAsync();

            if (courseId.HasValue)
                return RedirectToAction("Details", "Courses", new { area = "", id = courseId.Value });
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Enroll(int moduleId, string? returnUrl = null)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var result = await _courseService.EnrollFreeAsync(userId, moduleId);
        var learningUrl = Url.Action("Module", "Learning", new { area = "Student", moduleId = result.ModuleId })
            ?? $"/Student/Learning/Module/{result.ModuleId}";

        var isAjax = string.Equals(Request.Headers["X-Requested-With"], "XMLHttpRequest", StringComparison.OrdinalIgnoreCase)
            || Request.Headers.Accept.ToString().Contains("application/json", StringComparison.OrdinalIgnoreCase);

        if (isAjax)
        {
            var payload = new
            {
                status = result.Status,
                message = result.Message,
                moduleId = result.ModuleId,
                courseId = result.CourseId,
                learningUrl
            };
            return result.Status == "Error" ? BadRequest(payload) : Ok(payload);
        }

        TempData["ToastType"] = result.Status switch
        {
            "Success" => "success",
            "AlreadyEnrolled" => "warning",
            _ => "error"
        };
        TempData["ToastMessage"] = result.Message;

        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            return Redirect(returnUrl);

        var referer = Request.Headers.Referer.ToString();
        if (!string.IsNullOrWhiteSpace(referer) && Uri.TryCreate(referer, UriKind.Absolute, out var refUri) && Url.IsLocalUrl(refUri.PathAndQuery))
            return Redirect(refUri.PathAndQuery);

        if (result.CourseId > 0)
            return RedirectToAction("Details", "Courses", new { area = "", id = result.CourseId });

        return RedirectToAction(nameof(Index));
    }
}
