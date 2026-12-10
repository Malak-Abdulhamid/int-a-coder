using LearningPlatform.Data;
using LearningPlatform.Models.Platform;
using LearningPlatform.Services.Interfaces;
using LearningPlatform.ViewModels.Admin;
using LearningPlatform.ViewModels.Shared;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace LearningPlatform.Services;

public class AdminFinanceAndSystemService : IAdminFinanceAndSystemService
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<IdentityUser> _userManager;

    public AdminFinanceAndSystemService(ApplicationDbContext db, UserManager<IdentityUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    public async Task<AdminRefundRequestsViewModel> GetRefundRequestsAsync(string? statusFilter)
    {
        var filter = string.IsNullOrWhiteSpace(statusFilter) ? "All" : statusFilter;
        var q = _db.RefundRequests.AsNoTracking()
            .Include(r => r.Student)
            .Include(r => r.Payment).ThenInclude(p => p.Course)
            .Include(r => r.Payment).ThenInclude(p => p.Module)
            .AsQueryable();

        if (!string.Equals(filter, "All", StringComparison.OrdinalIgnoreCase))
            q = q.Where(r => r.Status == filter);

        var list = await q.OrderByDescending(r => r.RequestedAt).ToListAsync();
        var now = DateTime.UtcNow;

        return new AdminRefundRequestsViewModel
        {
            StatusFilter = filter,
            Requests = list.Select(r => new AdminRefundRequestItemViewModel
            {
                RefundRequestId = r.RefundRequestId,
                PaymentId = r.PaymentId,
                ProviderReference = r.Payment.ProviderReference ?? $"PAY-{r.PaymentId}",
                StudentName = $"{r.Student.FirstName} {r.Student.SecondName}",
                CourseName = r.Payment.Course.Name,
                ModuleName = $"Module {r.Payment.Module.ModuleOrder} · {r.Payment.Module.Name}",
                ReleaseType = r.Payment.Module.ReleaseType,
                AmountEgp = r.Payment.Amount,
                Reason = r.Reason,
                Status = r.Status,
                RequestedAt = r.RequestedAt,
                HoldExpires = r.Payment.HoldExpires,
                IsWithinRefundWindow = !r.Payment.HoldExpires.HasValue || r.Payment.HoldExpires.Value >= now
            }).ToList()
        };
    }

    public async Task<ServiceResult> DecideRefundAsync(string adminUserId, int refundRequestId, string decision, string? note)
    {
        if (decision is not ("Approved" or "Rejected"))
            return new(false, "Invalid refund decision.");

        var admin = await _db.Admins.AsNoTracking().SingleOrDefaultAsync(a => a.UserId == adminUserId);

        await using var tx = await _db.Database.BeginTransactionAsync();
        try
        {
            var req = await _db.RefundRequests
                .Include(r => r.Student)
                .Include(r => r.Payment).ThenInclude(p => p.Teacher)
                .Include(r => r.Payment).ThenInclude(p => p.Module)
                .FirstOrDefaultAsync(r => r.RefundRequestId == refundRequestId);

            if (req is null) return new(false, "Refund request not found.");

            req.Status = decision;
            req.ReviewedByAdminId = admin?.AdminId;
            req.AdminNote = note?.Trim();
            req.ResolvedAt = DateTime.UtcNow;

            if (decision == "Approved")
            {
                req.Payment.Status = "Denied";

                var modEnrollment = await _db.ModuleEnrollments
                    .FirstOrDefaultAsync(me => me.StudentId == req.StudentId && me.ModuleId == req.Payment.ModuleId);
                if (modEnrollment is not null)
                    modEnrollment.AccessStatus = false;

                _db.Notifications.Add(new Notification
                {
                    UserId = req.Payment.Teacher.UserId,
                    Title = $"Refund approved (#{req.RefundRequestId})",
                    Message = $"A refund of {req.Payment.Amount:N0} EGP was approved for {req.Payment.Module.Name}.",
                    TargetUrl = "/Teacher/Earnings",
                    CreatedAt = DateTime.UtcNow
                });
            }

            _db.Notifications.Add(new Notification
            {
                UserId = req.Student.UserId,
                Title = $"Refund request {decision.ToLowerInvariant()}",
                Message = $"Your refund request #{req.RefundRequestId} ({req.Payment.Amount:N0} EGP) has been {decision}.",
                TargetUrl = "/Student/Notifications",
                CreatedAt = DateTime.UtcNow
            });

            _db.AuditLogs.Add(new AuditLog
            {
                AdminUserId = adminUserId,
                Action = $"Refund{decision}",
                EntityName = "RefundRequest",
                EntityId = req.RefundRequestId.ToString(),
                Details = $"Refund #{req.RefundRequestId} marked {decision}. {note}",
                CreatedAt = DateTime.UtcNow
            });

            await _db.SaveChangesAsync();
            await tx.CommitAsync();
            return new(true);
        }
        catch
        {
            await tx.RollbackAsync();
            return new(false, "Could not process refund decision.");
        }
    }

    public async Task<AdminPaymentsViewModel> GetPaymentsAsync(string? statusFilter, string? searchReference)
    {
        var filter = string.IsNullOrWhiteSpace(statusFilter) ? "All" : statusFilter;
        var sharePct = await _db.PlatformSettings.AsNoTracking().Select(s => (int?)s.TeacherSharePercent).FirstOrDefaultAsync() ?? 90;

        var q = _db.PaymentTransactions.AsNoTracking()
            .Include(p => p.Student)
            .Include(p => p.Teacher)
            .Include(p => p.Course)
            .Include(p => p.Module)
            .AsQueryable();

        if (!string.Equals(filter, "All", StringComparison.OrdinalIgnoreCase))
            q = q.Where(p => p.Status == filter);

        if (!string.IsNullOrWhiteSpace(searchReference))
        {
            var s = searchReference.Trim();
            q = q.Where(p =>
                (p.ProviderReference != null && p.ProviderReference.Contains(s)) ||
                p.Student.FirstName.Contains(s) ||
                p.Student.SecondName.Contains(s));
        }

        var txs = await q.OrderByDescending(p => p.CreatedAt).ToListAsync();
        return new AdminPaymentsViewModel
        {
            StatusFilter = filter,
            SearchReference = searchReference,
            TotalVolumeEgp = txs.Where(t => t.Status == "Approved").Sum(t => t.Amount),
            Transactions = txs.Select(t => new AdminPaymentItemViewModel
            {
                PaymentId = t.PaymentId,
                ProviderReference = t.ProviderReference ?? $"PAY-{t.PaymentId}",
                StudentName = $"{t.Student.FirstName} {t.Student.SecondName}",
                TeacherName = $"{t.Teacher.FirstName} {t.Teacher.SecondName}",
                CourseName = t.Course.Name,
                ModuleName = $"Module {t.Module.ModuleOrder} · {t.Module.Name}",
                AmountEgp = t.Amount,
                TeacherShareEgp = t.Status == "Approved" ? t.Amount * sharePct / 100m : 0m,
                Status = t.Status,
                HoldExpires = t.HoldExpires,
                CreatedAt = t.CreatedAt
            }).ToList()
        };
    }

    public async Task<AdminPayoutMonitoringViewModel> GetPayoutMonitoringAsync()
    {
        var sharePct = await _db.PlatformSettings.AsNoTracking().Select(s => (int?)s.TeacherSharePercent).FirstOrDefaultAsync() ?? 90;
        var teachers = await _db.Teachers.AsNoTracking().ToListAsync();
        var approvedTxs = await _db.PaymentTransactions.AsNoTracking()
            .Where(p => p.Status == "Approved")
            .ToListAsync();
        var pendingRefunds = await _db.RefundRequests.AsNoTracking()
            .Include(r => r.Payment)
            .Where(r => r.Status == "Pending")
            .ToListAsync();

        var now = DateTime.UtcNow;
        var items = teachers.Select(t =>
        {
            var tTxs = approvedTxs.Where(p => p.TeacherId == t.TeacherId).ToList();
            var avail = tTxs.Where(p => p.HoldExpires == null || p.HoldExpires <= now).Sum(p => p.Amount * sharePct / 100m);
            var hold = tTxs.Where(p => p.HoldExpires != null && p.HoldExpires > now).Sum(p => p.Amount * sharePct / 100m);
            return new AdminTeacherPayoutItemViewModel
            {
                TeacherId = t.TeacherId,
                TeacherName = $"{t.FirstName} {t.SecondName}",
                AvailableBalanceEgp = avail,
                OnHoldBalanceEgp = hold,
                CompletedPurchasesCount = tTxs.Count,
                PendingRefundsCount = pendingRefunds.Count(r => r.Payment.TeacherId == t.TeacherId)
            };
        }).ToList();

        return new AdminPayoutMonitoringViewModel
        {
            TotalAvailableEgp = items.Sum(i => i.AvailableBalanceEgp),
            TotalOnHoldEgp = items.Sum(i => i.OnHoldBalanceEgp),
            Teachers = items
        };
    }

    public async Task<AdminUsersListViewModel> GetUsersAsync(string? roleFilter, string? search)
    {
        var rFilter = string.IsNullOrWhiteSpace(roleFilter) ? "All" : roleFilter;
        var users = await _userManager.Users.AsNoTracking().ToListAsync();

        var admins = await _db.Admins.AsNoTracking().ToDictionaryAsync(x => x.UserId, x => $"{x.FirstName} {x.SecondName}");
        var teachers = await _db.Teachers.AsNoTracking().ToDictionaryAsync(x => x.UserId, x => $"{x.FirstName} {x.SecondName}");
        var students = await _db.Students.AsNoTracking().ToDictionaryAsync(x => x.UserId, x => $"{x.FirstName} {x.SecondName}");
        var guardians = await _db.Guardians.AsNoTracking().ToDictionaryAsync(x => x.UserId, x => $"{x.FirstName} {x.SecondName}");
        var tas = await _db.TeachingAssistants.AsNoTracking().ToDictionaryAsync(x => x.UserId, x => $"{x.FirstName} {x.SecondName}");

        var rows = new List<AdminUserRowViewModel>();
        foreach (var u in users)
        {
            var roles = await _userManager.GetRolesAsync(u);
            var role = roles.FirstOrDefault() ?? "User";
            var name = admins.GetValueOrDefault(u.Id)
                ?? teachers.GetValueOrDefault(u.Id)
                ?? students.GetValueOrDefault(u.Id)
                ?? guardians.GetValueOrDefault(u.Id)
                ?? tas.GetValueOrDefault(u.Id)
                ?? u.UserName ?? u.Email ?? "User";

            rows.Add(new AdminUserRowViewModel
            {
                UserId = u.Id,
                FullName = name,
                Email = u.Email ?? string.Empty,
                Role = role,
                IsVerified = u.EmailConfirmed || u.PhoneNumberConfirmed,
                JoinedAt = DateTime.UtcNow
            });
        }

        if (!string.Equals(rFilter, "All", StringComparison.OrdinalIgnoreCase))
            rows = rows.Where(r => string.Equals(r.Role, rFilter, StringComparison.OrdinalIgnoreCase)).ToList();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim();
            rows = rows.Where(r =>
                r.FullName.Contains(s, StringComparison.OrdinalIgnoreCase) ||
                r.Email.Contains(s, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        return new AdminUsersListViewModel { RoleFilter = rFilter, SearchQuery = search, Users = rows };
    }

    public async Task<AdminUserDetailsViewModel?> GetUserDetailsAsync(string userId)
    {
        var u = await _userManager.FindByIdAsync(userId);
        if (u is null) return null;

        var role = (await _userManager.GetRolesAsync(u)).FirstOrDefault() ?? "User";
        string fullName = u.UserName ?? u.Email ?? "User";
        string? phone = u.PhoneNumber;

        if (role == "Student" && await _db.Students.AsNoTracking().FirstOrDefaultAsync(s => s.UserId == u.Id) is { } st)
        { fullName = $"{st.FirstName} {st.SecondName}"; phone = st.PhoneNumber ?? phone; }
        else if (role == "Teacher" && await _db.Teachers.AsNoTracking().FirstOrDefaultAsync(t => t.UserId == u.Id) is { } tc)
        { fullName = $"{tc.FirstName} {tc.SecondName}"; }
        else if (role == "Guardian" && await _db.Guardians.AsNoTracking().FirstOrDefaultAsync(g => g.UserId == u.Id) is { } gd)
        { fullName = $"{gd.FirstName} {gd.SecondName}"; phone = gd.PhoneNumber ?? phone; }
        else if (role == "Admin" && await _db.Admins.AsNoTracking().FirstOrDefaultAsync(a => a.UserId == u.Id) is { } ad)
        { fullName = $"{ad.FirstName} {ad.SecondName}"; }

        return new AdminUserDetailsViewModel
        {
            UserId = u.Id,
            FullName = fullName,
            Email = u.Email ?? string.Empty,
            PhoneNumber = phone,
            Role = role,
            IsVerified = u.EmailConfirmed || u.PhoneNumberConfirmed,
            JoinedAt = DateTime.UtcNow,
            SummaryNote = $"Active {role} account."
        };
    }

    public async Task<AdminNotificationsViewModel> GetNotificationsAsync(string userId)
    {
        var raw = await _db.Notifications.AsNoTracking()
            .Where(n => n.UserId == userId)
            .OrderByDescending(n => n.CreatedAt)
            .Take(50)
            .ToListAsync();

        var items = raw.Select(n => new NotificationItemViewModel
        {
            Id = n.NotificationId,
            Title = n.Title,
            Message = n.Message,
            TimeAgo = n.CreatedAt.ToString("dd MMM yyyy, HH:mm"),
            IsRead = n.IsRead,
            TargetUrl = n.TargetUrl
        }).ToList();

        return new AdminNotificationsViewModel { UnreadCount = items.Count(i => !i.IsRead), Notifications = items };
    }

    public async Task MarkAllNotificationsReadAsync(string userId)
    {
        await _db.Notifications
            .Where(n => n.UserId == userId && !n.IsRead)
            .ExecuteUpdateAsync(s => s.SetProperty(n => n.IsRead, true));
    }

    public async Task<AdminSettingsViewModel> GetSettingsAsync()
    {
        var s = await _db.PlatformSettings.AsNoTracking().FirstOrDefaultAsync();
        if (s is null) return new AdminSettingsViewModel();

        return new AdminSettingsViewModel
        {
            TeacherSharePercent = s.TeacherSharePercent,
            ProgressiveHoldDays = s.ProgressiveHoldDays,
            FullyRecordedHoldHours = s.FullyRecordedHoldHours,
            CourseLifecycleMonths = s.CourseLifecycleMonths,
            RequireFirstLessonBeforeApproval = s.RequireFirstLessonBeforeApproval
        };
    }

    public async Task<ServiceResult> UpdateSettingsAsync(string adminUserId, AdminSettingsViewModel model)
    {
        var s = await _db.PlatformSettings.FirstOrDefaultAsync();
        if (s is null)
        {
            s = new PlatformSetting();
            _db.PlatformSettings.Add(s);
        }

        s.TeacherSharePercent = model.TeacherSharePercent;
        s.ProgressiveHoldDays = model.ProgressiveHoldDays;
        s.FullyRecordedHoldHours = model.FullyRecordedHoldHours;
        s.CourseLifecycleMonths = model.CourseLifecycleMonths;
        s.RequireFirstLessonBeforeApproval = model.RequireFirstLessonBeforeApproval;
        s.UpdatedAt = DateTime.UtcNow;

        _db.AuditLogs.Add(new AuditLog
        {
            AdminUserId = adminUserId,
            Action = "UpdatePlatformSettings",
            EntityName = "PlatformSetting",
            EntityId = s.SettingId.ToString(),
            Details = $"Share={s.TeacherSharePercent}%, ProgHold={s.ProgressiveHoldDays}d, RecHold={s.FullyRecordedHoldHours}h, Lifecycle={s.CourseLifecycleMonths}m.",
            CreatedAt = DateTime.UtcNow
        });

        await _db.SaveChangesAsync();
        return new(true);
    }
}
