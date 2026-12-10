namespace LearningPlatform.ViewModels.Public;

public class CourseCatalogViewModel
{
    public string? SelectedGrade { get; set; }
    public string? SelectedTerm { get; set; }
    public string? SearchQuery { get; set; }
    public List<string> AvailableGrades { get; set; } = new();
    public List<string> AvailableTerms { get; set; } = new();
    public List<CourseCardViewModel> Courses { get; set; } = new();
}
