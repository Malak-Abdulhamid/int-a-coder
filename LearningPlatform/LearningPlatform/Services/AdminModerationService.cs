using LearningPlatform.Data;
using LearningPlatform.Models.Platform;
using LearningPlatform.Services.Interfaces;
using LearningPlatform.ViewModels.Admin;
using Microsoft.EntityFrameworkCore;

namespace LearningPlatform.Services;

public class AdminModerationService : IAdminModerationService
{
    private readonly ApplicationDbContext _db;

    public AdminModerationService(ApplicationDbContext db) => _db = db;

    public async Task<AdminComplaintsQueueViewModel> GetComplaintsAsync(string? typeFilter, string? statusFilter)
    {
        var tFilter = string.IsNullOrWhiteSpace(typeFilter) ? "All" : typeFilter;
        var sFilter = string.IsNullOrWhiteSpace(statusFilter) ? "All" : statusFilter;

        var q = _db.FeedbackTickets.AsNoTracking()
            .Include(t => t.SubmitterStudent)
            .Include(t => t.SubmitterTeacher)
            .Include(t => t.TargetTeacher)
            .Include(t => t.TargetAssistant)
            .AsQueryable();

        if (!string.Equals(tFilter, "All", StringComparison.OrdinalIgnoreCase))
            q = q.Where(t => t.Type == tFilter);
        if (!string.Equals(sFilter, "All", StringComparison.OrdinalIgnoreCase))
            q = q.Where(t => t.Status == sFilter);

        var list = await q.OrderByDescending(t => t.CreatedAt).Select(t => new AdminComplaintItemViewModel
        {
            TicketId = t.TicketId,
            Type = t.Type,
            SubmitterName = t.SubmitterStudent != null
                ? t.SubmitterStudent.FirstName + " " + t.SubmitterStudent.SecondName
                : t.SubmitterTeacher != null
                    ? t.SubmitterTeacher.FirstName + " " + t.SubmitterTeacher.SecondName
                    : "User",
            TargetPersonName = t.TargetTeacher != null
                ? t.TargetTeacher.FirstName + " " + t.TargetTeacher.SecondName
                : t.TargetAssistant != null
                    ? t.TargetAssistant.FirstName + " " + t.TargetAssistant.SecondName
                    : null,
            Description = t.Description,
            Status = t.Status,
            CreatedAt = t.CreatedAt
        }).ToListAsync();

        return new AdminComplaintsQueueViewModel { TypeFilter = tFilter, StatusFilter = sFilter, Tickets = list };
    }

    public async Task<ComplaintInvestigationViewModel?> GetComplaintInvestigationAsync(int ticketId)
    {
        var t = await _db.FeedbackTickets.AsNoTracking()
            .Include(x => x.SubmitterStudent)
            .Include(x => x.SubmitterTeacher)
            .Include(x => x.TargetTeacher)
            .Include(x => x.TargetAssistant)
            .FirstOrDefaultAsync(x => x.TicketId == ticketId);

        if (t is null) return null;

        return new ComplaintInvestigationViewModel
        {
            TicketId = t.TicketId,
            Type = t.Type,
            TargetRole = t.TargetRole,
            SubmitterName = t.SubmitterStudent != null
                ? $"{t.SubmitterStudent.FirstName} {t.SubmitterStudent.SecondName}"
                : t.SubmitterTeacher != null
                    ? $"{t.SubmitterTeacher.FirstName} {t.SubmitterTeacher.SecondName}"
                    : "User",
            TargetPersonName = t.TargetTeacher != null
                ? $"{t.TargetTeacher.FirstName} {t.TargetTeacher.SecondName}"
                : t.TargetAssistant != null
                    ? $"{t.TargetAssistant.FirstName} {t.TargetAssistant.SecondName}"
                    : null,
            Description = t.Description,
            CreatedAt = t.CreatedAt,
            Status = t.Status,
            ResolutionNotes = t.ResolutionNotes
        };
    }

    public async Task<ServiceResult> UpdateComplaintAsync(string adminUserId, ComplaintInvestigationViewModel model)
    {
        var admin = await _db.Admins.AsNoTracking().SingleOrDefaultAsync(a => a.UserId == adminUserId);
        var ticket = await _db.FeedbackTickets
            .Include(t => t.SubmitterStudent)
            .Include(t => t.SubmitterTeacher)
            .Include(t => t.TargetTeacher)
            .FirstOrDefaultAsync(t => t.TicketId == model.TicketId);

        if (ticket is null) return new(false, "Ticket not found.");

        ticket.Status = model.Status;
        ticket.ResolutionNotes = model.ResolutionNotes?.Trim();
        ticket.ResolvedByAdminId = admin?.AdminId;

        var submitterUserId = ticket.SubmitterStudent?.UserId ?? ticket.SubmitterTeacher?.UserId;
        if (!string.IsNullOrEmpty(submitterUserId))
        {
            _db.Notifications.Add(new Notification
            {
                UserId = submitterUserId,
                Title = $"Ticket #{ticket.TicketId} updated",
                Message = $"Your complaint status is now \"{ticket.Status}\".",
                TargetUrl = ticket.SubmitterStudentId.HasValue ? "/Student/Complaints/Create" : "/Teacher/Notifications",
                CreatedAt = DateTime.UtcNow
            });
        }

        if (ticket.Status == "Waiting for Teacher Response" && ticket.TargetTeacher is not null)
        {
            _db.Notifications.Add(new Notification
            {
                UserId = ticket.TargetTeacher.UserId,
                Title = $"Admin clarification requested (Ticket #{ticket.TicketId})",
                Message = ticket.ResolutionNotes ?? ticket.Description,
                TargetUrl = "/Teacher/Notifications",
                CreatedAt = DateTime.UtcNow
            });
        }

        _db.AuditLogs.Add(new AuditLog
        {
            AdminUserId = adminUserId,
            Action = "UpdateComplaint",
            EntityName = "FeedbackTicket",
            EntityId = ticket.TicketId.ToString(),
            Details = $"Updated ticket #{ticket.TicketId} to {ticket.Status}.",
            CreatedAt = DateTime.UtcNow
        });

        await _db.SaveChangesAsync();
        return new(true);
    }

    public async Task<AdminReviewModerationViewModel> GetReviewsAsync(string? statusFilter)
    {
        var filter = string.IsNullOrWhiteSpace(statusFilter) ? "All" : statusFilter;
        var q = _db.CourseReviews.AsNoTracking()
            .Include(r => r.Course).ThenInclude(c => c.Teacher)
            .Include(r => r.Student)
            .AsQueryable();

        if (!string.Equals(filter, "All", StringComparison.OrdinalIgnoreCase))
            q = q.Where(r => r.Status == filter);

        var disputedDescriptions = await _db.FeedbackTickets.AsNoTracking()
            .Where(t => t.Type == "ReviewDispute")
            .Select(t => t.Description)
            .ToListAsync();

        var reviews = await q.OrderByDescending(r => r.CreatedAt).ToListAsync();
        return new AdminReviewModerationViewModel
        {
            StatusFilter = filter,
            Reviews = reviews.Select(r => new AdminModerationReviewItemViewModel
            {
                ReviewId = r.ReviewId,
                CourseName = r.Course.Name,
                TeacherName = $"{r.Course.Teacher.FirstName} {r.Course.Teacher.SecondName}",
                StudentName = $"{r.Student.FirstName} {r.Student.SecondName}",
                RatingValue = r.RatingValue,
                WrittenReview = r.WrittenReview,
                Status = r.Status,
                IsEdited = r.IsEdited,
                IsTeacherDisputed = disputedDescriptions.Any(d => d.Contains($"#{r.ReviewId}")),
                CreatedAt = r.CreatedAt
            }).ToList()
        };
    }

    public async Task<ServiceResult> ModerateReviewAsync(string adminUserId, int reviewId, string action)
    {
        var review = await _db.CourseReviews.FirstOrDefaultAsync(r => r.ReviewId == reviewId);
        if (review is null) return new(false, "Review not found.");

        var nextStatus = string.Equals(action, "Hide", StringComparison.OrdinalIgnoreCase) ? "Hidden" : "Not Hidden";
        review.Status = nextStatus;

        _db.AuditLogs.Add(new AuditLog
        {
            AdminUserId = adminUserId,
            Action = "ModerateReview",
            EntityName = "CourseReview",
            EntityId = review.ReviewId.ToString(),
            Details = $"Set review #{review.ReviewId} status to {nextStatus}.",
            CreatedAt = DateTime.UtcNow
        });

        await _db.SaveChangesAsync();
        return new(true);
    }
}
