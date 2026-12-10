using System.Security.Claims;
using LearningPlatform.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LearningPlatform.Areas.Guardian.Controllers;

[Area("Guardian")]
[Authorize(Roles = "Guardian")]
public class ProgressController : Controller
{
    private readonly IGuardianService _service;

    public ProgressController(IGuardianService service) => _service = service;

    [HttpGet("/Guardian/Progress/{studentId:int?}")]
    [HttpGet("/Guardian/Progress/Index/{studentId:int?}")]
    public async Task<IActionResult> Index(int? studentId = null)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var res = await _service.GetCoursesProgressAsync(userId, studentId);
        if (!res.Allowed || res.Model is null) return Forbid();
        return View(res.Model);
    }
}
