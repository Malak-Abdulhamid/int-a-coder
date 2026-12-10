namespace LearningPlatform.ViewModels.Student;

public class MyCoursesViewModel
{
    public string? FilterStatus { get; set; } = "All"; // All | In Progress | Completed
    public List<EnrolledCourseCardViewModel> Courses { get; set; } = new();
}
