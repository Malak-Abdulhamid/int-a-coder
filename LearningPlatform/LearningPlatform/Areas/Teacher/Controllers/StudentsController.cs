using System.Security.Claims;
using LearningPlatform.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LearningPlatform.Areas.Teacher.Controllers;

[Area("Teacher")]
[Authorize(Roles = "Teacher")]
public class StudentsController : Controller
{
    private readonly ITeacherAnalyticsAndAccountService _service;

    public StudentsController(ITeacherAnalyticsAndAccountService service) => _service = service;

    [HttpGet]
    public async Task<IActionResult> Index(string? search = null)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        return View(await _service.GetStudentsAsync(userId, search));
    }

    [HttpGet("/Teacher/Students/Performance/{studentId:int}")]
    [HttpGet("/Teacher/Students/Performance")]
    public async Task<IActionResult> Performance(int studentId)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var model = await _service.GetStudentPerformanceAsync(userId, studentId);
        if (model is null) return NotFound();
        return View(model);
    }
}
