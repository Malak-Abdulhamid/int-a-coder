namespace LearningPlatform.ViewModels.Public;

public class CourseCardViewModel
{
    public int CourseId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string TeacherName { get; set; } = string.Empty;
    public string Grade { get; set; } = string.Empty;
    public string Term { get; set; } = string.Empty;
    public string? ImageUrl { get; set; }
    public decimal MinModulePrice { get; set; }
    public bool IsAllFree { get; set; }
    public int ModuleCount { get; set; }
    public double AverageRating { get; set; }
    public int ReviewCount { get; set; }
    public int EnrolledCount { get; set; }

    /// <summary>Optional short language tag & snippet for the Codex card banner (e.g. "Py", "C++", "JS").</summary>
    public string LanguageTag { get; set; } = "</>";
    public string CodeSnippet { get; set; } = string.Empty;
    public string BannerTone { get; set; } = "mint"; // mint | peach

    public string PriceDisplay => IsAllFree ? "Free" : $"From {MinModulePrice:N0} EGP";
}
