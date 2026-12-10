namespace LearningPlatform.ViewModels.Public;

public class HomeViewModel
{
    public List<CourseCardViewModel> FeaturedCourses { get; set; } = new();
    public int TotalCourses { get; set; }
    public int TotalStudents { get; set; }
    public int TotalTeachers { get; set; }
}
