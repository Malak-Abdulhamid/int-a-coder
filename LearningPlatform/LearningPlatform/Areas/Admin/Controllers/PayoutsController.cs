using LearningPlatform.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LearningPlatform.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class PayoutsController : Controller
{
    private readonly IAdminFinanceAndSystemService _service;

    public PayoutsController(IAdminFinanceAndSystemService service) => _service = service;

    [HttpGet]
    public async Task<IActionResult> Index() => View(await _service.GetPayoutMonitoringAsync());
}
