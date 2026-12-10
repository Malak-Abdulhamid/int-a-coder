using System.Security.Claims;
using LearningPlatform.Services.Interfaces;
using LearningPlatform.ViewModels.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LearningPlatform.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class ApprovalsController : Controller
{
    private readonly IAdminCourseService _service;

    public ApprovalsController(IAdminCourseService service) => _service = service;

    [HttpGet]
    public async Task<IActionResult> Index() => View(await _service.GetApprovalQueueAsync());

    [HttpGet]
    public async Task<IActionResult> Review(int id)
    {
        var model = await _service.GetApprovalReviewAsync(id);
        if (model is null) return NotFound();
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int id)
    {
        var adminUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var res = await _service.ApproveCourseAsync(adminUserId, id);
        TempData["AlertType"] = res.Succeeded ? "success" : "error";
        TempData["AlertTitle"] = res.Succeeded ? "Course approved" : "Approval blocked";
        TempData["AlertMessage"] = res.Succeeded
            ? $"Course #{id} has been approved and the teacher has been notified."
            : (res.ErrorMessage ?? "Could not approve course.");
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Reject(int id)
    {
        var model = await _service.GetRejectCourseAsync(id);
        if (model is null) return NotFound();
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(CourseRejectionViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var adminUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var res = await _service.RejectCourseAsync(adminUserId, model);
        if (!res.Succeeded)
        {
            ModelState.AddModelError(string.Empty, res.ErrorMessage ?? "Could not reject course.");
            return View(model);
        }

        TempData["AlertType"] = "warning";
        TempData["AlertTitle"] = "Course rejected";
        TempData["AlertMessage"] = $"Revision notes sent to {model.TeacherName} for \"{model.CourseName}\".";
        return RedirectToAction(nameof(Index));
    }
}
