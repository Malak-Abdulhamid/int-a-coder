namespace LearningPlatform.ViewModels.Shared;

/// <summary>One navigation entry in a role sidebar.</summary>
public class SidebarLinkViewModel
{
    public string Label { get; set; } = string.Empty;
    public string Icon { get; set; } = "dot";
    /// <summary>Area controller name. Null = page not built yet (rendered as "#").</summary>
    public string? Controller { get; set; }
    public string Action { get; set; } = "Index";
    /// <summary>Optional area override (e.g. "" for public root controller). Null uses SidebarViewModel.Area.</summary>
    public string? AreaOverride { get; set; }
    /// <summary>Optional counter (e.g. unread notifications). TODO: Backend supplies real values.</summary>
    public int? Count { get; set; }

    public SidebarLinkViewModel() { }

    public SidebarLinkViewModel(string label, string icon, string? controller = null, int? count = null, string action = "Index", string? areaOverride = null)
    {
        Label = label;
        Icon = icon;
        Controller = controller;
        Count = count;
        Action = action;
        AreaOverride = areaOverride;
    }
}

/// <summary>Model for the shared sidebar shell partial.</summary>
public class SidebarViewModel
{
    public string Area { get; set; } = string.Empty;
    public string RoleLabel { get; set; } = string.Empty;
    public List<SidebarLinkViewModel> Links { get; set; } = new();
}
