using System.Security.Claims;
using LearningPlatform.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LearningPlatform.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class RefundsController : Controller
{
    private readonly IAdminFinanceAndSystemService _service;

    public RefundsController(IAdminFinanceAndSystemService service) => _service = service;

    [HttpGet]
    public async Task<IActionResult> Index(string status = "All")
        => View(await _service.GetRefundRequestsAsync(status));

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Decide(int refundRequestId, string decision, string? note)
    {
        var adminUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var res = await _service.DecideRefundAsync(adminUserId, refundRequestId, decision, note);
        TempData["AlertType"] = res.Succeeded ? (decision == "Approved" ? "success" : "warning") : "error";
        TempData["AlertTitle"] = res.Succeeded ? $"Refund #{refundRequestId} {decision}" : "Refund decision failed";
        TempData["AlertMessage"] = res.Succeeded ? "Decision recorded and notifications sent." : (res.ErrorMessage ?? "Error.");
        return RedirectToAction(nameof(Index));
    }
}
