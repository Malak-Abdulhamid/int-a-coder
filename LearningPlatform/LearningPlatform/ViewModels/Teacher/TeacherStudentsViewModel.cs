namespace LearningPlatform.ViewModels.Teacher;

public class TeacherStudentRowViewModel
{
    public int StudentId { get; set; }
    public string StudentName { get; set; } = string.Empty;
    public string Grade { get; set; } = string.Empty;
    public string CourseName { get; set; } = string.Empty;
    public double ProgressPercent { get; set; }
    public double AverageScorePercent { get; set; }
    public DateTime LastActiveAt { get; set; }
}

public class TeacherStudentsViewModel
{
    public string? SearchQuery { get; set; }
    public List<TeacherStudentRowViewModel> Students { get; set; } = new();
}

public class StudentPerformanceRecordViewModel
{
    public string AssessmentTitle { get; set; } = string.Empty;
    public string Type { get; set; } = "Module Quiz";
    public decimal? Grade { get; set; }
    public decimal MaxGrade { get; set; }
    public string Status { get; set; } = "Graded";
    public DateTime SubmittedAt { get; set; }
}

public class StudentPerformanceViewModel
{
    public int StudentId { get; set; }
    public string StudentName { get; set; } = string.Empty;
    public string Grade { get; set; } = string.Empty;
    public string CourseName { get; set; } = string.Empty;
    public double ProgressPercent { get; set; }
    public double AverageScorePercent { get; set; }
    public int CompletedLessons { get; set; }
    public int TotalLessons { get; set; }
    public List<StudentPerformanceRecordViewModel> Assessments { get; set; } = new();
}
