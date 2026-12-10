using LearningPlatform.Data;
using LearningPlatform.Services.Interfaces;
using LearningPlatform.ViewModels.Public;
using Microsoft.EntityFrameworkCore;

namespace LearningPlatform.Services;

public class PublicTeacherService : IPublicTeacherService
{
    private static readonly string[] AccentVariants = { "mint", "peach", "slate" };
    private readonly ApplicationDbContext _db;

    public PublicTeacherService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<TeachersIndexViewModel> GetTeachersDirectoryAsync(string? search, string? grade)
    {
        var teachers = await _db.Teachers.AsNoTracking()
            .Include(t => t.Courses.Where(c => c.Status == "Approved"))
                .ThenInclude(c => c.CourseReviews.Where(r => r.Status == "Not Hidden"))
            .OrderBy(t => t.FirstName)
            .ThenBy(t => t.SecondName)
            .ToListAsync();

        var allMapped = teachers.Select((t, idx) =>
        {
            var fullName = $"{t.FirstName} {t.SecondName}".Trim();
            var initials = string.Concat(
                fullName.Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(2).Select(p => char.ToUpperInvariant(p[0])));
            if (string.IsNullOrEmpty(initials)) initials = "T";

            var title = !string.IsNullOrWhiteSpace(t.Degree)
                ? t.Degree.Trim()
                : "Computer Science Educator";

            var bio = !string.IsNullOrWhiteSpace(t.School)
                ? $"Computer Science educator at {t.School.Trim()}."
                : "Passionate educator on int(a) coder.";

            var approvedCourses = t.Courses
                .OrderByDescending(c => c.CreatedAt)
                .ToList();

            var allReviews = approvedCourses.SelectMany(c => c.CourseReviews).ToList();
            var avgRating = allReviews.Count > 0 ? Math.Round(allReviews.Average(r => r.RatingValue), 1) : 0;

            return new TeacherDirectoryItemViewModel
            {
                TeacherId = t.TeacherId,
                FullName = fullName,
                Initials = initials,
                Title = title,
                Bio = bio,
                School = t.School,
                ExperienceYears = t.ExperienceYear ?? 0,
                AvatarUrl = TeacherAnalyticsAndAccountService.ResolveTeacherAvatarUrl(t.TeacherId, t.ProfilePictureData),
                Grades = approvedCourses
                    .Select(c => c.Grade)
                    .Where(g => !string.IsNullOrWhiteSpace(g))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .OrderBy(g => g)
                    .ToList(),
                CoursesCount = approvedCourses.Count,
                AverageRating = avgRating,
                ReviewsCount = allReviews.Count,
                AccentVariant = AccentVariants[idx % AccentVariants.Length],
                PublishedCourses = approvedCourses.Select(c => new TeacherPublishedCourseViewModel
                {
                    CourseId = c.CourseId,
                    CourseTitle = c.Name,
                    Grade = c.Grade
                }).ToList()
            };
        }).ToList();

        var availableGrades = allMapped
            .SelectMany(t => t.Grades)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(g => g)
            .ToList();

        IEnumerable<TeacherDirectoryItemViewModel> filtered = allMapped;

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            filtered = filtered.Where(t =>
                t.FullName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                t.Title.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                t.Bio.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                (t.School is not null && t.School.Contains(term, StringComparison.OrdinalIgnoreCase)) ||
                t.PublishedCourses.Any(c => c.CourseTitle.Contains(term, StringComparison.OrdinalIgnoreCase)));
        }

        if (!string.IsNullOrWhiteSpace(grade))
        {
            var g = grade.Trim();
            filtered = filtered.Where(t => t.Grades.Any(x => x.Equals(g, StringComparison.OrdinalIgnoreCase)));
        }

        return new TeachersIndexViewModel
        {
            Teachers = filtered.ToList(),
            AvailableGrades = availableGrades,
            SearchQuery = search,
            SelectedGrade = grade,
            TotalTeachersCount = allMapped.Count
        };
    }
}
