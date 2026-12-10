using System.Text.RegularExpressions;

namespace LearningPlatform.ViewModels.Student;

public class LessonVideoItemViewModel
{
    public string OriginalUrl { get; set; } = string.Empty;
    public string? YouTubeVideoId { get; set; }
    public string Title { get; set; } = string.Empty;
    public bool HasStartedPlaying { get; set; }
}

public class LessonPlayerViewModel
{
    private static readonly Regex YouTubeIdRegex = new(
        @"(?:youtube\.com/(?:watch\?(?:.*&)?v=|embed/|shorts/)|youtu\.be/)([A-Za-z0-9_-]{11})",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public int CourseId { get; set; }
    public string CourseName { get; set; } = string.Empty;
    public int ModuleId { get; set; }
    public string ModuleName { get; set; } = string.Empty;
    public int LessonId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int LessonOrder { get; set; }
    public List<string> VideoUrls { get; set; } = new();
    public List<LessonVideoItemViewModel> Videos { get; set; } = new();
    public bool HasStartedVideo { get; set; }
    /// <summary>Completed | In Progress | Didn't Start</summary>
    public string Status { get; set; } = "In Progress";
    public int? NextLessonId { get; set; }
    public int? PreviousLessonId { get; set; }
    public int? LessonQuizId { get; set; }
    public int? AssignmentId { get; set; }

    /// <summary>
    /// Extracts the 11-character YouTube Video ID from standard YouTube URLs
    /// (watch?v=, youtu.be/, embed/, shorts/). Returns null if invalid.
    /// </summary>
    public static string? ExtractYouTubeVideoId(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
            return null;

        var match = YouTubeIdRegex.Match(url.Trim());
        return match.Success ? match.Groups[1].Value : null;
    }
}
