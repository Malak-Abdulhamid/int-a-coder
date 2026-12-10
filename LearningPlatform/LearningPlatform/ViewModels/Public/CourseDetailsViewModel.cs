namespace LearningPlatform.ViewModels.Public;

public class CourseDetailsViewModel
{
    public int CourseId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string TeacherName { get; set; } = string.Empty;
    public string? TeacherAvatarUrl { get; set; }
    public string Grade { get; set; } = string.Empty;
    public string Term { get; set; } = string.Empty;
    public string? ImageUrl { get; set; }
    public int EnrolledCount { get; set; }
    public double AverageRating { get; set; }
    public int ReviewCount { get; set; }
    public string LanguageTag { get; set; } = "</>";
    public string CodeSnippet { get; set; } = string.Empty;
    public string BannerTone { get; set; } = "mint";
    public List<ModulePreviewViewModel> Modules { get; set; } = new();
    public List<CourseReviewItemViewModel> Reviews { get; set; } = new();

    public bool IsAllFree => Modules.Count > 0 && Modules.All(m => m.IsFree);
    public decimal MinPaidModulePrice => Modules.Where(m => !m.IsFree).Select(m => m.Price).DefaultIfEmpty(0).Min();
    public string StartingPriceDisplay => IsAllFree ? "Free" : $"From {MinPaidModulePrice:N0} EGP";
}
