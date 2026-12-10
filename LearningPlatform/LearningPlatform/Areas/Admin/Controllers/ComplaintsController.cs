using System.Security.Claims;
using LearningPlatform.Services.Interfaces;
using LearningPlatform.ViewModels.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LearningPlatform.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class ComplaintsController : Controller
{
    private readonly IAdminModerationService _service;

    public ComplaintsController(IAdminModerationService service) => _service = service;

    [HttpGet]
    public async Task<IActionResult> Index(string type = "All", string status = "All")
        => View(await _service.GetComplaintsAsync(type, status));

    [HttpGet]
    public async Task<IActionResult> Investigate(int id)
    {
        var model = await _service.GetComplaintInvestigationAsync(id);
        if (model is null) return NotFound();
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Investigate(ComplaintInvestigationViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var adminUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var res = await _service.UpdateComplaintAsync(adminUserId, model);
        if (!res.Succeeded)
        {
            ModelState.AddModelError(string.Empty, res.ErrorMessage ?? "Could not update ticket.");
            return View(model);
        }

        TempData["AlertType"] = "success";
        TempData["AlertTitle"] = $"Ticket #{model.TicketId} updated";
        TempData["AlertMessage"] = $"Status set to {model.Status}.";
        return RedirectToAction(nameof(Index));
    }
}
