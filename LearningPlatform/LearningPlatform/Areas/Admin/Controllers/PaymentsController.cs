using LearningPlatform.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LearningPlatform.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class PaymentsController : Controller
{
    private readonly IAdminFinanceAndSystemService _service;

    public PaymentsController(IAdminFinanceAndSystemService service) => _service = service;

    [HttpGet]
    public async Task<IActionResult> Index(string status = "All", string? search = null)
        => View(await _service.GetPaymentsAsync(status, search));
}
