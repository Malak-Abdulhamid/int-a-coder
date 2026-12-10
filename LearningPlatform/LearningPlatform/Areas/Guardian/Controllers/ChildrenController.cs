using System.Security.Claims;
using LearningPlatform.Services.Interfaces;
using LearningPlatform.ViewModels.Guardian;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LearningPlatform.Areas.Guardian.Controllers;

[Area("Guardian")]
[Authorize(Roles = "Guardian")]
public class ChildrenController : Controller
{
    private readonly IGuardianService _service;

    public ChildrenController(IGuardianService service) => _service = service;

    [HttpGet]
    public async Task<IActionResult> Link()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        return View(await _service.GetLinkChildAsync(userId));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Link(LinkChildViewModel model)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        if (!ModelState.IsValid)
        {
            var fresh = await _service.GetLinkChildAsync(userId);
            model.GuardianPhoneVerified = fresh.GuardianPhoneVerified;
            model.ExistingLinks = fresh.ExistingLinks;
            return View(model);
        }

        var res = await _service.LinkChildAsync(userId, model);
        if (!res.Succeeded)
        {
            ModelState.AddModelError(string.Empty, res.ErrorMessage ?? "Could not link child.");
            var fresh = await _service.GetLinkChildAsync(userId);
            model.GuardianPhoneVerified = fresh.GuardianPhoneVerified;
            model.ExistingLinks = fresh.ExistingLinks;
            return View(model);
        }

        TempData["AlertType"] = "success";
        TempData["AlertTitle"] = "Link request submitted";
        TempData["AlertMessage"] = $"Verification request sent for {model.StudentPhoneNumber}. Academic data unlocks once verified.";
        return RedirectToAction(nameof(Link));
    }

    [HttpGet("/Guardian/Children/Overview/{studentId:int}")]
    [HttpGet("/Guardian/Children/Overview")]
    public async Task<IActionResult> Overview(int studentId)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var res = await _service.GetChildOverviewAsync(userId, studentId);
        if (!res.Allowed || res.Model is null) return Forbid();
        return View(res.Model);
    }
}
