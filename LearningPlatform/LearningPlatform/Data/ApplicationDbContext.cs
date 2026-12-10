using LearningPlatform.Models.Assessments;
using LearningPlatform.Models.Courses;
using LearningPlatform.Models.Identity;
using LearningPlatform.Models.Operations;
using LearningPlatform.Models.Platform;
using LearningPlatform.Models.Progress;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace LearningPlatform.Data;

public class ApplicationDbContext : IdentityDbContext<IdentityUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

    // 5.1 Identity & Actor Profiles
    public DbSet<Admin> Admins => Set<Admin>();
    public DbSet<Guardian> Guardians => Set<Guardian>();
    public DbSet<Student> Students => Set<Student>();
    public DbSet<Monitorship> Monitorships => Set<Monitorship>();
    public DbSet<Teacher> Teachers => Set<Teacher>();
    public DbSet<TeachingAssistant> TeachingAssistants => Set<TeachingAssistant>();

    // 5.2 Course Structure
    public DbSet<Course> Courses => Set<Course>();
    public DbSet<CourseTA> CourseTAs => Set<CourseTA>();
    public DbSet<Module> Modules => Set<Module>();
    public DbSet<Lesson> Lessons => Set<Lesson>();

    // 5.3 Assessments
    public DbSet<QuizModule> QuizModules => Set<QuizModule>();
    public DbSet<QuizLesson> QuizLessons => Set<QuizLesson>();
    public DbSet<Assignment> Assignments => Set<Assignment>();
    public DbSet<Mcq> Mcqs => Set<Mcq>();
    public DbSet<Choice> Choices => Set<Choice>();
    public DbSet<QuestionWritten> QuestionWrittens => Set<QuestionWritten>();

    // 5.4 Progress & Submissions
    public DbSet<Enrollment> Enrollments => Set<Enrollment>();
    public DbSet<ModuleEnrollment> ModuleEnrollments => Set<ModuleEnrollment>();
    public DbSet<LessonProgress> LessonProgresses => Set<LessonProgress>();
    public DbSet<QuizAttempt> QuizAttempts => Set<QuizAttempt>();
    public DbSet<QuizAttemptAnswer> QuizAttemptAnswers => Set<QuizAttemptAnswer>();
    public DbSet<AssignmentSubmission> AssignmentSubmissions => Set<AssignmentSubmission>();

    // 5.5 Financials, Reviews & Tickets
    public DbSet<PaymentTransaction> PaymentTransactions => Set<PaymentTransaction>();
    public DbSet<RefundRequest> RefundRequests => Set<RefundRequest>();
    public DbSet<CourseReview> CourseReviews => Set<CourseReview>();
    public DbSet<FeedbackTicket> FeedbackTickets => Set<FeedbackTicket>();

    // 5.6 Supporting Platform Entities
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<PlatformSetting> PlatformSettings => Set<PlatformSetting>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);

        // ============================================================
        // 5.1 Identity & Actor Profile Entities
        // ============================================================
        b.Entity<Admin>(e =>
        {
            e.HasKey(x => x.AdminId);
            e.Property(x => x.UserId).HasMaxLength(450).IsRequired();
            e.Property(x => x.FirstName).HasMaxLength(50).IsRequired();
            e.Property(x => x.SecondName).HasMaxLength(50).IsRequired();
            e.Property(x => x.DateJoined).HasColumnType("date").HasDefaultValueSql("CAST(GETUTCDATE() AS date)");
            e.HasIndex(x => x.UserId).IsUnique();
            e.HasOne(x => x.User).WithOne().HasForeignKey<Admin>(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
            e.ToTable(t => t.HasCheckConstraint("CK_Admin_Age", "[Age] IS NULL OR [Age] >= 18"));
        });

        b.Entity<Guardian>(e =>
        {
            e.HasKey(x => x.GuardianId);
            e.Property(x => x.UserId).HasMaxLength(450).IsRequired();
            e.Property(x => x.FirstName).HasMaxLength(50).IsRequired();
            e.Property(x => x.SecondName).HasMaxLength(50).IsRequired();
            e.Property(x => x.PhoneNumber).HasMaxLength(20);
            e.Property(x => x.PhoneVerified).HasDefaultValue(false);
            e.HasIndex(x => x.UserId).IsUnique();
            e.HasOne(x => x.User).WithOne().HasForeignKey<Guardian>(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<Student>(e =>
        {
            e.HasKey(x => x.StudentId);
            e.Property(x => x.UserId).HasMaxLength(450).IsRequired();
            e.Property(x => x.FirstName).HasMaxLength(50).IsRequired();
            e.Property(x => x.SecondName).HasMaxLength(50).IsRequired();
            e.Property(x => x.StudyYear).HasMaxLength(50).IsRequired();
            e.Property(x => x.School).HasMaxLength(100);
            e.Property(x => x.PhoneNumber).HasMaxLength(20);
            e.Property(x => x.PhoneVerified).HasDefaultValue(false);
            e.HasIndex(x => x.UserId).IsUnique();
            e.HasOne(x => x.User).WithOne().HasForeignKey<Student>(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
            e.ToTable(t => t.HasCheckConstraint("CK_Student_Age", "[Age] IS NULL OR ([Age] >= 10 AND [Age] <= 25)"));
        });

        b.Entity<Monitorship>(e =>
        {
            e.HasKey(x => new { x.GuardianId, x.StudentId });
            e.Property(x => x.IsVerified).HasDefaultValue(false);
            e.Property(x => x.CreatedAt).HasDefaultValueSql("GETUTCDATE()");
            e.HasOne(x => x.Guardian).WithMany(g => g.Monitorships).HasForeignKey(x => x.GuardianId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Student).WithMany(s => s.Monitorships).HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<Teacher>(e =>
        {
            e.HasKey(x => x.TeacherId);
            e.Property(x => x.UserId).HasMaxLength(450).IsRequired();
            e.Property(x => x.FirstName).HasMaxLength(50).IsRequired();
            e.Property(x => x.SecondName).HasMaxLength(50).IsRequired();
            e.Property(x => x.ExperienceYear).HasDefaultValue(0);
            e.Property(x => x.Degree).HasMaxLength(100);
            e.Property(x => x.School).HasMaxLength(100);
            e.Property(x => x.ProfilePictureData).HasColumnType("varbinary(max)");
            e.Property(x => x.ProfilePictureContentType).HasMaxLength(100);
            e.HasIndex(x => x.UserId).IsUnique();
            e.HasOne(x => x.User).WithOne().HasForeignKey<Teacher>(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
            e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_Teacher_Age", "[Age] IS NULL OR [Age] >= 20");
                t.HasCheckConstraint("CK_Teacher_ExperienceYear", "[ExperienceYear] IS NULL OR [ExperienceYear] >= 0");
            });
        });

        b.Entity<TeachingAssistant>(e =>
        {
            e.HasKey(x => x.AssistantId);
            e.Property(x => x.UserId).HasMaxLength(450).IsRequired();
            e.Property(x => x.FirstName).HasMaxLength(50).IsRequired();
            e.Property(x => x.SecondName).HasMaxLength(50).IsRequired();
            e.Property(x => x.Degree).HasMaxLength(100);
            e.HasIndex(x => x.UserId).IsUnique();
            e.HasOne(x => x.User).WithOne().HasForeignKey<TeachingAssistant>(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
            e.ToTable(t => t.HasCheckConstraint("CK_TeachingAssistant_Age", "[Age] IS NULL OR [Age] >= 18"));
        });

        // ============================================================
        // 5.2 Course Structure Entities
        // ============================================================
        b.Entity<Course>(e =>
        {
            e.HasKey(x => x.CourseId);
            e.Property(x => x.Name).HasMaxLength(150).IsRequired();
            e.Property(x => x.Grade).HasMaxLength(50).IsRequired();
            e.Property(x => x.UrlImage).HasMaxLength(500);
            e.Property(x => x.CoverImageData).HasColumnType("varbinary(max)");
            e.Property(x => x.CoverImageContentType).HasMaxLength(100);
            e.Property(x => x.Term).HasMaxLength(50).IsRequired();
            e.Property(x => x.Status).HasMaxLength(50).IsRequired().HasDefaultValue("Pending");
            e.Property(x => x.CreatedAt).HasDefaultValueSql("GETUTCDATE()");
            e.HasOne(x => x.Teacher).WithMany(t => t.Courses).HasForeignKey(x => x.TeacherId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.Status, x.Grade, x.Term });
            e.ToTable(t => t.HasCheckConstraint("CK_Course_Status", "[Status] IN ('Approved', 'Pending', 'Archived', 'Rejected')"));
        });

        b.Entity<CourseTA>(e =>
        {
            e.HasKey(x => new { x.CourseId, x.AssistantId });
            e.HasOne(x => x.Course).WithMany(c => c.CourseTAs).HasForeignKey(x => x.CourseId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Assistant).WithMany(a => a.CourseTAs).HasForeignKey(x => x.AssistantId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<Module>(e =>
        {
            e.HasKey(x => x.ModuleId);
            e.Property(x => x.Name).HasMaxLength(150).IsRequired();
            e.Property(x => x.ReleaseType).HasMaxLength(50).IsRequired().HasDefaultValue("Progressive");
            e.Property(x => x.Price).HasPrecision(18, 2).HasDefaultValue(0.00m);
            e.HasOne(x => x.Course).WithMany(c => c.Modules).HasForeignKey(x => x.CourseId).OnDelete(DeleteBehavior.Restrict);
            e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_Module_Order", "[ModuleOrder] >= 1");
                t.HasCheckConstraint("CK_Module_ReleaseType", "[ReleaseType] IN ('Progressive', 'FullyRecorded')");
                t.HasCheckConstraint("CK_Module_Price", "[Price] >= 0");
            });
        });

        b.Entity<Lesson>(e =>
        {
            e.HasKey(x => x.LessonId);
            e.Property(x => x.Title).HasMaxLength(150).IsRequired();
            e.Property(x => x.VideoUrl).HasMaxLength(500);
            e.HasOne(x => x.Module).WithMany(m => m.Lessons).HasForeignKey(x => x.ModuleId).OnDelete(DeleteBehavior.Cascade);
            e.ToTable(t => t.HasCheckConstraint("CK_Lesson_Order", "[LessonOrder] >= 1"));
        });

        // ============================================================
        // 5.3 Assessment Entities
        // ============================================================
        b.Entity<QuizModule>(e =>
        {
            e.HasKey(x => x.QuizModuleId);
            e.Property(x => x.Title).HasMaxLength(150).IsRequired();
            e.Property(x => x.TotalMarks).HasPrecision(5, 2);
            e.Property(x => x.QuizOrder).HasDefaultValue(1);
            e.HasIndex(x => x.ModuleId).IsUnique();
            e.HasOne(x => x.Module).WithOne(m => m.QuizModule).HasForeignKey<QuizModule>(x => x.ModuleId).OnDelete(DeleteBehavior.Restrict);
            e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_QuizModule_TotalMarks", "[TotalMarks] > 0");
                t.HasCheckConstraint("CK_QuizModule_Order", "[QuizOrder] >= 1");
                t.HasCheckConstraint("CK_QuizModule_MaxAttempts", "[MaxAttempts] IS NULL OR [MaxAttempts] >= 1");
            });
        });

        b.Entity<QuizLesson>(e =>
        {
            e.HasKey(x => x.QuizLessonId);
            e.Property(x => x.Title).HasMaxLength(150).IsRequired();
            e.Property(x => x.TotalMarks).HasPrecision(5, 2);
            e.Property(x => x.QuizOrder).HasDefaultValue(1);
            e.HasOne(x => x.Lesson).WithMany(l => l.QuizLessons).HasForeignKey(x => x.LessonId).OnDelete(DeleteBehavior.Cascade);
            e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_QuizLesson_TotalMarks", "[TotalMarks] > 0");
                t.HasCheckConstraint("CK_QuizLesson_Order", "[QuizOrder] >= 1");
                t.HasCheckConstraint("CK_QuizLesson_MaxAttempts", "[MaxAttempts] IS NULL OR [MaxAttempts] >= 1");
            });
        });

        b.Entity<Assignment>(e =>
        {
            e.HasKey(x => x.AssignmentId);
            e.Property(x => x.Title).HasMaxLength(150).IsRequired();
            e.Property(x => x.MaxGrade).HasPrecision(5, 2);
            e.Property(x => x.CreatedAt).HasDefaultValueSql("GETUTCDATE()");
            e.HasOne(x => x.Lesson).WithMany(l => l.Assignments).HasForeignKey(x => x.LessonId).OnDelete(DeleteBehavior.Cascade);
            e.ToTable(t => t.HasCheckConstraint("CK_Assignment_MaxGrade", "[MaxGrade] > 0"));
        });

        b.Entity<Mcq>(e =>
        {
            e.HasKey(x => x.McqId);
            e.Property(x => x.QuestionText).IsRequired();
            e.Property(x => x.Marks).HasPrecision(5, 2);
            e.HasOne(x => x.QuizModule).WithMany(q => q.Mcqs).HasForeignKey(x => x.QuizModuleId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.QuizLesson).WithMany(q => q.Mcqs).HasForeignKey(x => x.QuizLessonId).OnDelete(DeleteBehavior.Cascade);
            e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_Mcq_Marks", "[Marks] > 0");
                t.HasCheckConstraint("CK_Mcq_Order", "[QuestionOrder] >= 1");
                t.HasCheckConstraint("CK_Mcq_ParentXor", "([QuizModuleId] IS NOT NULL AND [QuizLessonId] IS NULL) OR ([QuizModuleId] IS NULL AND [QuizLessonId] IS NOT NULL)");
            });
        });

        b.Entity<Choice>(e =>
        {
            e.HasKey(x => x.ChoiceId);
            e.Property(x => x.ChoiceText).HasMaxLength(500).IsRequired();
            e.Property(x => x.IsCorrect).HasDefaultValue(false);
            e.HasOne(x => x.Mcq).WithMany(m => m.Choices).HasForeignKey(x => x.McqId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.McqId, x.ChoiceOrder }).IsUnique();
            e.ToTable(t => t.HasCheckConstraint("CK_Choice_Order", "[ChoiceOrder] >= 1"));
        });

        b.Entity<QuestionWritten>(e =>
        {
            e.HasKey(x => x.WrittenQuestionId);
            e.Property(x => x.QuestionText).IsRequired();
            e.Property(x => x.Marks).HasPrecision(5, 2);
            e.Property(x => x.Status).HasMaxLength(50).HasDefaultValue("Active");
            e.HasOne(x => x.QuizModule).WithMany(q => q.WrittenQuestions).HasForeignKey(x => x.QuizModuleId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.QuizLesson).WithMany(q => q.WrittenQuestions).HasForeignKey(x => x.QuizLessonId).OnDelete(DeleteBehavior.Cascade);
            e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_QuestionWritten_Marks", "[Marks] > 0");
                t.HasCheckConstraint("CK_QuestionWritten_Order", "[QuestionOrder] >= 1");
                t.HasCheckConstraint("CK_QuestionWritten_ParentXor", "([QuizModuleId] IS NOT NULL AND [QuizLessonId] IS NULL) OR ([QuizModuleId] IS NULL AND [QuizLessonId] IS NOT NULL)");
            });
        });

        // ============================================================
        // 5.4 Progress & Submission Entities
        // ============================================================
        b.Entity<Enrollment>(e =>
        {
            e.HasKey(x => x.EnrollmentId);
            e.Property(x => x.Date).HasDefaultValueSql("GETUTCDATE()");
            e.Property(x => x.AccessStatus).HasDefaultValue(false);
            e.Property(x => x.EnrollmentType).HasMaxLength(50).IsRequired();
            e.HasOne(x => x.Student).WithMany(s => s.Enrollments).HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Course).WithMany(c => c.Enrollments).HasForeignKey(x => x.CourseId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.StudentId, x.CourseId }).IsUnique();
        });

        b.Entity<ModuleEnrollment>(e =>
        {
            e.HasKey(x => x.ModuleEnrollmentId);
            e.Property(x => x.AccessStatus).HasDefaultValue(false);
            e.Property(x => x.EnrolledAt).HasDefaultValueSql("GETUTCDATE()");
            e.HasOne(x => x.Student).WithMany(s => s.ModuleEnrollments).HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Module).WithMany(m => m.ModuleEnrollments).HasForeignKey(x => x.ModuleId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.StudentId, x.ModuleId }).IsUnique();
        });

        b.Entity<LessonProgress>(e =>
        {
            e.HasKey(x => x.ProgressId);
            e.Property(x => x.Status).HasMaxLength(50).IsRequired().HasDefaultValue("Didn't Start");
            e.Property(x => x.VideoCompleted).HasDefaultValue(false);
            e.Property(x => x.LastAccessed).HasDefaultValueSql("GETUTCDATE()");
            e.HasOne(x => x.Student).WithMany(s => s.LessonProgresses).HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Lesson).WithMany(l => l.LessonProgresses).HasForeignKey(x => x.LessonId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.StudentId, x.LessonId }).IsUnique();
            e.ToTable(t => t.HasCheckConstraint("CK_LessonProgress_Status", "[Status] IN ('Completed', 'In Progress', 'Didn''t Start')"));
        });

        b.Entity<QuizAttempt>(e =>
        {
            e.HasKey(x => x.AttemptId);
            e.Property(x => x.StartedAt).HasDefaultValueSql("GETUTCDATE()");
            e.Property(x => x.AttemptNumber).HasDefaultValue(1);
            e.Property(x => x.Grade).HasPrecision(5, 2);
            e.HasOne(x => x.Student).WithMany(s => s.QuizAttempts).HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.QuizModule).WithMany(q => q.QuizAttempts).HasForeignKey(x => x.QuizModuleId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.QuizLesson).WithMany(q => q.QuizAttempts).HasForeignKey(x => x.QuizLessonId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.StudentId, x.QuizModuleId, x.AttemptNumber }).IsUnique().HasFilter("[QuizModuleId] IS NOT NULL");
            e.HasIndex(x => new { x.StudentId, x.QuizLessonId, x.AttemptNumber }).IsUnique().HasFilter("[QuizLessonId] IS NOT NULL");
            e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_QuizAttempt_AttemptNumber", "[AttemptNumber] >= 1");
                t.HasCheckConstraint("CK_QuizAttempt_Grade", "[Grade] IS NULL OR [Grade] >= 0");
                t.HasCheckConstraint("CK_QuizAttempt_SubmittedAt", "[SubmittedAt] IS NULL OR [SubmittedAt] >= [StartedAt]");
                t.HasCheckConstraint("CK_QuizAttempt_ParentXor", "([QuizModuleId] IS NOT NULL AND [QuizLessonId] IS NULL) OR ([QuizModuleId] IS NULL AND [QuizLessonId] IS NOT NULL)");
            });
        });

        b.Entity<QuizAttemptAnswer>(e =>
        {
            e.HasKey(x => x.AnswerId);
            e.Property(x => x.MarksAwarded).HasPrecision(5, 2);
            e.HasOne(x => x.Attempt).WithMany(a => a.Answers).HasForeignKey(x => x.AttemptId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Mcq).WithMany(m => m.AttemptAnswers).HasForeignKey(x => x.McqId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.WrittenQuestion).WithMany(w => w.AttemptAnswers).HasForeignKey(x => x.WrittenQuestionId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.SelectedChoice).WithMany(c => c.SelectedInAnswers).HasForeignKey(x => x.SelectedChoiceId).OnDelete(DeleteBehavior.Restrict);
            e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_QuizAttemptAnswer_Marks", "[MarksAwarded] IS NULL OR [MarksAwarded] >= 0");
                t.HasCheckConstraint("CK_QuizAttemptAnswer_QuestionXor", "([McqId] IS NOT NULL AND [WrittenQuestionId] IS NULL) OR ([McqId] IS NULL AND [WrittenQuestionId] IS NOT NULL)");
            });
        });

        b.Entity<AssignmentSubmission>(e =>
        {
            e.HasKey(x => x.SubmissionId);
            e.Property(x => x.Grade).HasPrecision(5, 2);
            e.Property(x => x.Status).HasMaxLength(50).IsRequired().HasDefaultValue("Submitted");
            e.Property(x => x.SubmissionContentUrl).HasMaxLength(2048).IsRequired();
            e.Property(x => x.SubmittedAt).HasDefaultValueSql("GETUTCDATE()");
            e.HasOne(x => x.Assignment).WithMany(a => a.Submissions).HasForeignKey(x => x.AssignmentId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Student).WithMany(s => s.AssignmentSubmissions).HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Cascade);
            e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_AssignmentSubmission_Grade", "[Grade] IS NULL OR [Grade] >= 0");
                t.HasCheckConstraint("CK_AssignmentSubmission_GradedAt", "[GradedAt] IS NULL OR [GradedAt] >= [SubmittedAt]");
            });
        });

        // ============================================================
        // 5.5 Financials, Reviews & Tickets Entities
        // ============================================================
        b.Entity<PaymentTransaction>(e =>
        {
            e.HasKey(x => x.PaymentId);
            e.Property(x => x.Amount).HasPrecision(18, 2);
            e.Property(x => x.Status).HasMaxLength(50).IsRequired().HasDefaultValue("Pending");
            e.Property(x => x.ProviderReference).HasMaxLength(100);
            e.Property(x => x.CreatedAt).HasDefaultValueSql("GETUTCDATE()");
            e.HasIndex(x => x.ProviderReference).IsUnique().HasFilter("[ProviderReference] IS NOT NULL");
            e.HasOne(x => x.Student).WithMany(s => s.PaymentTransactions).HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Course).WithMany(c => c.PaymentTransactions).HasForeignKey(x => x.CourseId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Module).WithMany(m => m.PaymentTransactions).HasForeignKey(x => x.ModuleId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Teacher).WithMany(t => t.PaymentTransactions).HasForeignKey(x => x.TeacherId).OnDelete(DeleteBehavior.Restrict);
            e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_PaymentTransaction_Amount", "[Amount] >= 0");
                t.HasCheckConstraint("CK_PaymentTransaction_Status", "[Status] IN ('Approved', 'Pending', 'Denied')");
            });
        });

        b.Entity<RefundRequest>(e =>
        {
            e.HasKey(x => x.RefundRequestId);
            e.Property(x => x.Reason).IsRequired();
            e.Property(x => x.Status).HasMaxLength(50).IsRequired().HasDefaultValue("Pending");
            e.Property(x => x.RequestedAt).HasDefaultValueSql("GETUTCDATE()");
            e.HasOne(x => x.Payment).WithMany(p => p.RefundRequests).HasForeignKey(x => x.PaymentId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Student).WithMany(s => s.RefundRequests).HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.ReviewedByAdmin).WithMany(a => a.ReviewedRefundRequests).HasForeignKey(x => x.ReviewedByAdminId).OnDelete(DeleteBehavior.SetNull);
            e.ToTable(t => t.HasCheckConstraint("CK_RefundRequest_Status", "[Status] IN ('Pending', 'Approved', 'Rejected')"));
        });

        b.Entity<CourseReview>(e =>
        {
            e.HasKey(x => x.ReviewId);
            e.Property(x => x.Status).HasMaxLength(50).IsRequired().HasDefaultValue("Not Hidden");
            e.Property(x => x.IsEdited).HasDefaultValue(false);
            e.Property(x => x.CreatedAt).HasDefaultValueSql("GETUTCDATE()");
            e.HasIndex(x => new { x.StudentId, x.CourseId }).IsUnique();
            e.HasOne(x => x.Student).WithMany(s => s.CourseReviews).HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Course).WithMany(c => c.CourseReviews).HasForeignKey(x => x.CourseId).OnDelete(DeleteBehavior.Restrict);
            e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_CourseReview_Rating", "[RatingValue] >= 1 AND [RatingValue] <= 5");
                t.HasCheckConstraint("CK_CourseReview_Status", "[Status] IN ('Hidden', 'Not Hidden')");
            });
        });

        b.Entity<FeedbackTicket>(e =>
        {
            e.HasKey(x => x.TicketId);
            e.Property(x => x.TargetRole).HasMaxLength(50).IsRequired();
            e.Property(x => x.Type).HasMaxLength(50).IsRequired();
            e.Property(x => x.Description).IsRequired();
            e.Property(x => x.Status).HasMaxLength(50).IsRequired().HasDefaultValue("In Review");
            e.Property(x => x.CreatedAt).HasDefaultValueSql("GETUTCDATE()");
            e.HasOne(x => x.SubmitterStudent).WithMany(s => s.SubmittedTickets).HasForeignKey(x => x.SubmitterStudentId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.SubmitterTeacher).WithMany(t => t.SubmittedTickets).HasForeignKey(x => x.SubmitterTeacherId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.TargetTeacher).WithMany(t => t.TargetedTickets).HasForeignKey(x => x.TargetTeacherId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.TargetAssistant).WithMany(a => a.TargetedTickets).HasForeignKey(x => x.TargetAssistantId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.ResolvedByAdmin).WithMany(a => a.ResolvedTickets).HasForeignKey(x => x.ResolvedByAdminId).OnDelete(DeleteBehavior.SetNull);
            e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_FeedbackTicket_Status", "[Status] IN ('In Review', 'Resolved', 'Waiting for Teacher Response')");
                t.HasCheckConstraint("CK_FeedbackTicket_SubmitterXor", "([SubmitterStudentId] IS NOT NULL AND [SubmitterTeacherId] IS NULL) OR ([SubmitterStudentId] IS NULL AND [SubmitterTeacherId] IS NOT NULL)");
            });
        });

        // ============================================================
        // 5.6 Supporting Platform Entities
        // ============================================================
        b.Entity<Notification>(e =>
        {
            e.HasKey(x => x.NotificationId);
            e.Property(x => x.UserId).HasMaxLength(450).IsRequired();
            e.Property(x => x.Title).HasMaxLength(150).IsRequired();
            e.Property(x => x.Message).HasMaxLength(1000).IsRequired();
            e.Property(x => x.TargetUrl).HasMaxLength(500);
            e.Property(x => x.IsRead).HasDefaultValue(false);
            e.Property(x => x.CreatedAt).HasDefaultValueSql("GETUTCDATE()");
            e.HasIndex(x => new { x.UserId, x.IsRead });
            e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<AuditLog>(e =>
        {
            e.HasKey(x => x.AuditLogId);
            e.Property(x => x.AdminUserId).HasMaxLength(450).IsRequired();
            e.Property(x => x.Action).HasMaxLength(100).IsRequired();
            e.Property(x => x.EntityName).HasMaxLength(100).IsRequired();
            e.Property(x => x.EntityId).HasMaxLength(100).IsRequired();
            e.Property(x => x.CreatedAt).HasDefaultValueSql("GETUTCDATE()");
            e.HasOne(x => x.AdminUser).WithMany().HasForeignKey(x => x.AdminUserId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<PlatformSetting>(e =>
        {
            e.HasKey(x => x.SettingId);
            e.Property(x => x.TeacherSharePercent).HasDefaultValue(90);
            e.Property(x => x.ProgressiveHoldDays).HasDefaultValue(7);
            e.Property(x => x.FullyRecordedHoldHours).HasDefaultValue(24);
            e.Property(x => x.CourseLifecycleMonths).HasDefaultValue(12);
            e.Property(x => x.RequireFirstLessonBeforeApproval).HasDefaultValue(true);
            e.Property(x => x.UpdatedAt).HasDefaultValueSql("GETUTCDATE()");
        });
    }
}
