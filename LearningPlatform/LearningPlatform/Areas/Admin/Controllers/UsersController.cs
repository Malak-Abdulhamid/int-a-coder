using LearningPlatform.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LearningPlatform.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class UsersController : Controller
{
    private readonly IAdminFinanceAndSystemService _service;

    public UsersController(IAdminFinanceAndSystemService service) => _service = service;

    [HttpGet]
    public async Task<IActionResult> Index(string role = "All", string? search = null)
        => View(await _service.GetUsersAsync(role, search));

    [HttpGet]
    public async Task<IActionResult> Details(string id)
    {
        var model = await _service.GetUserDetailsAsync(id);
        if (model is null) return NotFound();
        return View(model);
    }
}
