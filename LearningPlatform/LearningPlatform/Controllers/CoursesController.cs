using System.Security.Claims;
using LearningPlatform.Data;
using LearningPlatform.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LearningPlatform.Controllers;

public class CoursesController : Controller
{
    private readonly IPublicCourseService _courseService;
    private readonly ApplicationDbContext _db;

    public CoursesController(IPublicCourseService courseService, ApplicationDbContext db)
    {
        _courseService = courseService;
        _db = db;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? grade, string? term, string? search)
    {
        var model = await _courseService.GetCatalogAsync(grade, term, search);
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var studentUserId = User.Identity?.IsAuthenticated == true && User.IsInRole("Student")
            ? User.FindFirstValue(ClaimTypes.NameIdentifier)
            : null;
        var model = await _courseService.GetCourseDetailsAsync(id, studentUserId);
        if (model is null)
            return NotFound();

        return View(model);
    }

    [HttpGet]
    [AllowAnonymous]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public async Task<IActionResult> CoverImage(int id)
    {
        var img = await _db.Courses.AsNoTracking()
            .Where(c => c.CourseId == id)
            .Select(c => new { c.CoverImageData, c.CoverImageContentType })
            .FirstOrDefaultAsync();

        if (img?.CoverImageData is null || img.CoverImageData.Length == 0)
            return NotFound();

        return File(img.CoverImageData, img.CoverImageContentType ?? "image/jpeg");
    }

    [HttpGet("/Teachers/Avatar/{id:int}")]
    [AllowAnonymous]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public async Task<IActionResult> TeacherAvatar(int id)
    {
        var avatar = await _db.Teachers.AsNoTracking()
            .Where(t => t.TeacherId == id)
            .Select(t => new { t.ProfilePictureData, t.ProfilePictureContentType })
            .FirstOrDefaultAsync();

        if (avatar?.ProfilePictureData is null || avatar.ProfilePictureData.Length == 0)
            return NotFound();

        return File(avatar.ProfilePictureData, avatar.ProfilePictureContentType ?? "image/jpeg");
    }
}
