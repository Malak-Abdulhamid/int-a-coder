using System.Diagnostics;
using LearningPlatform.ViewModels.Shared;
using Microsoft.AspNetCore.Mvc;

namespace LearningPlatform.Controllers;

/// <summary>Codex error and access pages (Error and Access States.svg).</summary>
[Route("Error")]
public class ErrorController : Controller
{
    // Re-executed by UseStatusCodePagesWithReExecute("/Error/Status/{0}")
    [Route("Status/{code:int}")]
    public IActionResult Status(int code) => code switch
    {
        403 => AccessDenied(),
        404 => NotFoundPage(),
        _ => ServerError()
    };

    [Route("NotFound")]
    public IActionResult NotFoundPage()
    {
        Response.StatusCode = StatusCodes.Status404NotFound;
        return View("NotFound");
    }

    // TODO: Backend — set Identity cookie AccessDeniedPath = "/Error/AccessDenied"
    [Route("AccessDenied")]
    public IActionResult AccessDenied()
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return View("AccessDenied");
    }

    [Route("ServerError")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult ServerError()
    {
        Response.StatusCode = StatusCodes.Status500InternalServerError;
        var requestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier;
        return View("ServerError", new ErrorPageViewModel
        {
            RequestId = requestId,
            // Short, non-sensitive reference the user can quote to support.
            Reference = "CX-" + Math.Abs(requestId.GetHashCode() % 10000).ToString("D4")
        });
    }
}
