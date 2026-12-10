using LearningPlatform.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LearningPlatform.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class DashboardController : Controller
{
    private readonly IAdminCourseService _service;

    public DashboardController(IAdminCourseService service) => _service = service;

    public async Task<IActionResult> Index() => View(await _service.GetDashboardAsync());
}
