using System.Security.Claims;
using LearningPlatform.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LearningPlatform.Areas.Teacher.Controllers;

[Area("Teacher")]
[Authorize(Roles = "Teacher")]
public class AnalyticsController : Controller
{
    private readonly ITeacherAnalyticsAndAccountService _service;

    public AnalyticsController(ITeacherAnalyticsAndAccountService service) => _service = service;

    [HttpGet("/Teacher/Analytics/{courseId:int?}")]
    [HttpGet("/Teacher/Analytics/Index/{courseId:int?}")]
    public async Task<IActionResult> Index(int? courseId = null)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var model = await _service.GetCourseAnalyticsAsync(userId, courseId);
        if (model is null) return NotFound();
        return View(model);
    }
}
