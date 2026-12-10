using System.Security.Claims;
using LearningPlatform.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LearningPlatform.Areas.Guardian.Controllers;

[Area("Guardian")]
[Authorize(Roles = "Guardian")]
public class DashboardController : Controller
{
    private readonly IGuardianService _service;

    public DashboardController(IGuardianService service) => _service = service;

    public async Task<IActionResult> Index()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        return View(await _service.GetDashboardAsync(userId));
    }
}
