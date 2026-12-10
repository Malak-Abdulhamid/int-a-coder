using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LearningPlatform.Areas.TeachingAssistant.Controllers;

[Area("TeachingAssistant")]
[Authorize(Roles = "TeachingAssistant")]
public class DashboardController : Controller
{
    // Stub action: renders the Teaching Assistant workspace shell. Feature content arrives in later checkpoints.
    public IActionResult Index()
    {
        return View();
    }
}
