using System.Security.Claims;
using LearningPlatform.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LearningPlatform.Areas.Student.Controllers;

[Area("Student")]
[Authorize(Roles = "Student")]
public class ProgressController : Controller
{
    private readonly IStudentActivityService _activityService;

    public ProgressController(IStudentActivityService activityService) => _activityService = activityService;

    public async Task<IActionResult> Index()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        return View(await _activityService.GetProgressAsync(userId));
    }
}
