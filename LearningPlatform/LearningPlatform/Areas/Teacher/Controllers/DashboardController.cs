using System.Security.Claims;
using LearningPlatform.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LearningPlatform.Areas.Teacher.Controllers;

[Area("Teacher")]
[Authorize(Roles = "Teacher")]
public class DashboardController : Controller
{
    private readonly ITeacherCourseService _courseService;

    public DashboardController(ITeacherCourseService courseService) => _courseService = courseService;

    public async Task<IActionResult> Index()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        return View(await _courseService.GetDashboardAsync(userId));
    }
}
