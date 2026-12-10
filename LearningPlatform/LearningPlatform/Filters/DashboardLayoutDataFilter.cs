using LearningPlatform.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace LearningPlatform.Filters;

/// <summary>
/// Populates ViewData["UserDisplayName"] and ViewData["Notifications"] for authenticated users
/// on every MVC controller action.
/// </summary>
public class DashboardLayoutDataFilter : IAsyncActionFilter
{
    private readonly ILayoutDataService _layoutDataService;

    public DashboardLayoutDataFilter(ILayoutDataService layoutDataService)
    {
        _layoutDataService = layoutDataService;
    }

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        if (context.Controller is Controller controller &&
            context.HttpContext.User.Identity?.IsAuthenticated == true)
        {
            var data = await _layoutDataService.GetForUserAsync(context.HttpContext.User);
            controller.ViewData["UserDisplayName"] = data.DisplayName;
            controller.ViewData["Notifications"] = data.Notifications;
            controller.ViewData["SidebarCounts"] = data.SidebarCounts;
            controller.ViewData["UserAvatarUrl"] = data.AvatarUrl;
        }

        await next();
    }
}
