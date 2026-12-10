using System.Security.Claims;
using LearningPlatform.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LearningPlatform.Areas.Teacher.Controllers;

[Area("Teacher")]
[Authorize(Roles = "Teacher")]
public class EarningsController : Controller
{
    private readonly ITeacherAnalyticsAndAccountService _service;

    public EarningsController(ITeacherAnalyticsAndAccountService service) => _service = service;

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        return View(await _service.GetEarningsAsync(userId));
    }
}
