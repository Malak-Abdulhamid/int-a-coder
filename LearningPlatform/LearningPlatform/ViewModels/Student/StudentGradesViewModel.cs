namespace LearningPlatform.ViewModels.Student;

public class GradeItemViewModel
{
    public string CourseName { get; set; } = string.Empty;
    public string AssessmentTitle { get; set; } = string.Empty;
    public string AssessmentType { get; set; } = "Module Quiz"; // Module Quiz | Lesson Quiz | Assignment
    public decimal? Grade { get; set; }
    public decimal MaxGrade { get; set; }
    public string Status { get; set; } = "Graded"; // Graded | Submitted | Pending
    public string? Feedback { get; set; }
    public DateTime SubmittedAt { get; set; }
}

public class StudentGradesViewModel
{
    public double AveragePercent { get; set; }
    public int GradedCount { get; set; }
    public int PendingCount { get; set; }
    public List<GradeItemViewModel> Items { get; set; } = new();
}
