using System.Security.Claims;
using LearningPlatform.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LearningPlatform.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class CoursesController : Controller
{
    private readonly IAdminCourseService _service;

    public CoursesController(IAdminCourseService service) => _service = service;

    [HttpGet]
    public async Task<IActionResult> Index(string status = "All")
        => View(await _service.GetCoursesLifecycleAsync(status));

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Archive(int id)
    {
        var adminUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var res = await _service.ArchiveCourseAsync(adminUserId, id);
        TempData["AlertType"] = res.Succeeded ? "info" : "error";
        TempData["AlertTitle"] = res.Succeeded ? "Course archived" : "Archive failed";
        TempData["AlertMessage"] = res.Succeeded
            ? $"Course #{id} is now Archived. Historical grades and financial records are preserved."
            : (res.ErrorMessage ?? "Could not archive course.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var adminUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var res = await _service.DeleteCourseAsync(adminUserId, id);
        TempData["AlertType"] = res.Succeeded ? "warning" : "error";
        TempData["AlertTitle"] = res.Succeeded ? "Course updated" : "Delete failed";
        TempData["AlertMessage"] = res.ErrorMessage ?? $"Course #{id} removed.";
        return RedirectToAction(nameof(Index));
    }
}
