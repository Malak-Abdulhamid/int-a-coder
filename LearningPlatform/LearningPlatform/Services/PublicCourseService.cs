using LearningPlatform.Data;
using LearningPlatform.Models.Courses;
using LearningPlatform.Services.Interfaces;
using LearningPlatform.ViewModels.Public;
using Microsoft.EntityFrameworkCore;

namespace LearningPlatform.Services;

public class PublicCourseService : IPublicCourseService
{
    private readonly ApplicationDbContext _db;

    public PublicCourseService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<HomeViewModel> GetHomeViewModelAsync()
    {
        var approvedCourses = await _db.Courses
            .AsNoTracking()
            .Where(c => c.Status == "Approved")
            .Include(c => c.Teacher)
            .Include(c => c.Modules)
            .Include(c => c.Enrollments)
            .Include(c => c.CourseReviews.Where(r => r.Status == "Not Hidden"))
            .OrderByDescending(c => c.CreatedAt)
            .Take(6)
            .ToListAsync();

        var totalApproved = await _db.Courses.CountAsync(c => c.Status == "Approved");
        var totalStudents = await _db.Students.CountAsync();
        var totalTeachers = await _db.Teachers.CountAsync();

        return new HomeViewModel
        {
            FeaturedCourses = approvedCourses.Take(3).Select(MapToCard).ToList(),
            TotalCourses = totalApproved,
            TotalStudents = totalStudents,
            TotalTeachers = totalTeachers
        };
    }

    public async Task<CourseCatalogViewModel> GetCatalogAsync(string? grade, string? term, string? search)
    {
        IQueryable<Course> query = _db.Courses
            .AsNoTracking()
            .Where(c => c.Status == "Approved")
            .Include(c => c.Teacher)
            .Include(c => c.Modules)
            .Include(c => c.Enrollments)
            .Include(c => c.CourseReviews.Where(r => r.Status == "Not Hidden"));

        if (!string.IsNullOrWhiteSpace(grade))
            query = query.Where(c => c.Grade == grade);

        if (!string.IsNullOrWhiteSpace(term))
            query = query.Where(c => c.Term == term);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var q = search.Trim();
            query = query.Where(c =>
                c.Name.Contains(q) ||
                (c.Description != null && c.Description.Contains(q)) ||
                c.Teacher.FirstName.Contains(q) ||
                c.Teacher.SecondName.Contains(q));
        }

        var courses = await query
            .OrderByDescending(c => c.CreatedAt)
            .ToListAsync();

        return new CourseCatalogViewModel
        {
            SelectedGrade = grade,
            SelectedTerm = term,
            SearchQuery = search,
            AvailableGrades = new List<string> { "First Secondary", "Second Secondary" },
            AvailableTerms = new List<string> { "Term 1", "Term 2" },
            Courses = courses.Select(MapToCard).ToList()
        };
    }

    public async Task<CourseDetailsViewModel?> GetCourseDetailsAsync(int courseId, string? studentUserId = null)
    {
        var course = await _db.Courses
            .AsNoTracking()
            .Where(c => c.CourseId == courseId && c.Status == "Approved")
            .Include(c => c.Teacher)
            .Include(c => c.Enrollments)
            .Include(c => c.Modules)
                .ThenInclude(m => m.QuizModule)
            .Include(c => c.Modules)
                .ThenInclude(m => m.Lessons)
                    .ThenInclude(l => l.QuizLessons)
            .Include(c => c.Modules)
                .ThenInclude(m => m.Lessons)
                    .ThenInclude(l => l.Assignments)
            .Include(c => c.CourseReviews.Where(r => r.Status == "Not Hidden"))
                .ThenInclude(r => r.Student)
            .FirstOrDefaultAsync();

        if (course is null)
            return null;

        var visibleReviews = course.CourseReviews
            .OrderByDescending(r => r.CreatedAt)
            .Select(r => new CourseReviewItemViewModel
            {
                ReviewId = r.ReviewId,
                StudentName = $"{r.Student.FirstName} {r.Student.SecondName[..1]}.",
                RatingValue = r.RatingValue,
                WrittenReview = r.WrittenReview,
                CreatedAt = r.CreatedAt,
                IsEdited = r.IsEdited
            })
            .ToList();

        var enrolledModuleIds = new HashSet<int>();
        if (!string.IsNullOrEmpty(studentUserId))
        {
            var studentId = await _db.Students.AsNoTracking()
                .Where(s => s.UserId == studentUserId)
                .Select(s => (int?)s.StudentId)
                .FirstOrDefaultAsync();

            if (studentId.HasValue)
            {
                enrolledModuleIds = (await _db.ModuleEnrollments.AsNoTracking()
                    .Where(me => me.StudentId == studentId.Value && me.AccessStatus)
                    .Select(me => me.ModuleId)
                    .ToListAsync()).ToHashSet();
            }
        }

        var (langTag, snippet, tone) = GetBannerMeta(course.Name);

        return new CourseDetailsViewModel
        {
            CourseId = course.CourseId,
            Name = course.Name,
            Description = course.Description ?? string.Empty,
            TeacherName = $"{course.Teacher.FirstName} {course.Teacher.SecondName}",
            TeacherAvatarUrl = TeacherAnalyticsAndAccountService.ResolveTeacherAvatarUrl(course.Teacher.TeacherId, course.Teacher.ProfilePictureData),
            Grade = course.Grade,
            Term = course.Term,
            ImageUrl = TeacherCourseService.ResolveCoverImageUrl(course.CourseId, course.CoverImageData, course.UrlImage),
            EnrolledCount = course.Enrollments.Count,
            AverageRating = visibleReviews.Count > 0 ? Math.Round(visibleReviews.Average(r => r.RatingValue), 1) : 0,
            ReviewCount = visibleReviews.Count,
            LanguageTag = langTag,
            CodeSnippet = snippet,
            BannerTone = tone,
            Modules = course.Modules
                .OrderBy(m => m.ModuleOrder)
                .Select(m => new ModulePreviewViewModel
                {
                    ModuleId = m.ModuleId,
                    Name = m.Name,
                    Description = m.Description,
                    ModuleOrder = m.ModuleOrder,
                    ReleaseType = m.ReleaseType,
                    Price = m.Price,
                    HasMandatoryQuiz = m.QuizModule is not null,
                    IsEnrolled = enrolledModuleIds.Contains(m.ModuleId),
                    Lessons = m.Lessons
                        .OrderBy(l => l.LessonOrder)
                        .Select(l => new LessonPreviewViewModel
                        {
                            LessonId = l.LessonId,
                            Title = l.Title,
                            LessonOrder = l.LessonOrder,
                            HasQuiz = l.QuizLessons.Count > 0,
                            HasAssignment = l.Assignments.Count > 0
                        })
                        .ToList()
                })
                .ToList(),
            Reviews = visibleReviews
        };
    }

    private static CourseCardViewModel MapToCard(Course c)
    {
        var isAllFree = c.Modules.Count == 0 || c.Modules.All(m => m.Price <= 0);
        var minPaidPrice = c.Modules.Where(m => m.Price > 0).Select(m => m.Price).DefaultIfEmpty(0).Min();
        var reviewCount = c.CourseReviews.Count;
        var avgRating = reviewCount > 0 ? Math.Round(c.CourseReviews.Average(r => r.RatingValue), 1) : 0;
        var (langTag, snippet, tone) = GetBannerMeta(c.Name);

        return new CourseCardViewModel
        {
            CourseId = c.CourseId,
            Name = c.Name,
            TeacherName = $"{c.Teacher.FirstName} {c.Teacher.SecondName}",
            Grade = c.Grade,
            Term = c.Term,
            ImageUrl = TeacherCourseService.ResolveCoverImageUrl(c.CourseId, c.CoverImageData, c.UrlImage),
            MinModulePrice = isAllFree ? 0 : minPaidPrice,
            IsAllFree = isAllFree,
            ModuleCount = c.Modules.Count,
            AverageRating = avgRating,
            ReviewCount = reviewCount,
            EnrolledCount = c.Enrollments.Count,
            LanguageTag = langTag,
            CodeSnippet = snippet,
            BannerTone = tone
        };
    }

    private static (string Tag, string Snippet, string Tone) GetBannerMeta(string courseName)
    {
        var lower = courseName.ToLowerInvariant();
        if (lower.Contains("python"))
            return ("Py", "for step in range(5):\n    learn()\n    build_tomorrow()", "mint");
        if (lower.Contains("c++"))
            return ("C++", "while (curious) {\n    solve(problem);\n}", "mint");
        if (lower.Contains("html") || lower.Contains("css") || lower.Contains("web"))
            return ("</>", "<main class=\"future\">\n  <h1>Hello, world!</h1>\n</main>", "peach");
        if (lower.Contains("javascript") || lower.Contains("js"))
            return ("JS", "const nextStep = () => {\n  return buildSomething();\n};", "mint");
        return ("</>", "learn()\nbuild_tomorrow()", "mint");
    }
}
