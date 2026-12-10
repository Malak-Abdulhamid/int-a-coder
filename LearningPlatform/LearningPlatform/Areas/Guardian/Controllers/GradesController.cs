using System.Security.Claims;
using LearningPlatform.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LearningPlatform.Areas.Guardian.Controllers;

[Area("Guardian")]
[Authorize(Roles = "Guardian")]
public class GradesController : Controller
{
    private readonly IGuardianService _service;

    public GradesController(IGuardianService service) => _service = service;

    [HttpGet("/Guardian/Grades/{studentId:int?}")]
    [HttpGet("/Guardian/Grades/Index/{studentId:int?}")]
    public async Task<IActionResult> Index(int? studentId = null, string? filter = "All")
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var res = await _service.GetGradesAsync(userId, studentId, filter);
        if (!res.Allowed || res.Model is null) return Forbid();
        return View(res.Model);
    }
}
