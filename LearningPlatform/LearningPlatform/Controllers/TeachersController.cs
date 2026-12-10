using LearningPlatform.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LearningPlatform.Controllers;

[AllowAnonymous]
public class TeachersController : Controller
{
    private readonly IPublicTeacherService _teacherService;

    public TeachersController(IPublicTeacherService teacherService)
    {
        _teacherService = teacherService;
    }

    [HttpGet("/Teachers")]
    public async Task<IActionResult> Index(string? search, string? grade)
    {
        var model = await _teacherService.GetTeachersDirectoryAsync(search, grade);
        return View(model);
    }
}
