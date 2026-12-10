using LearningPlatform.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace LearningPlatform.Controllers;

public class HomeController : Controller
{
    private readonly IPublicCourseService _courseService;

    public HomeController(IPublicCourseService courseService)
    {
        _courseService = courseService;
    }

    public async Task<IActionResult> Index()
    {
        var model = await _courseService.GetHomeViewModelAsync();
        return View(model);
    }

    public IActionResult Privacy()
    {
        return View();
    }

    // Legacy template route — errors are handled by ErrorController.
    public IActionResult Error() => RedirectToAction("ServerError", "Error");
}
