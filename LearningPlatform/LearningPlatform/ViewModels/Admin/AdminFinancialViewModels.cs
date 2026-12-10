namespace LearningPlatform.ViewModels.Admin;

public class AdminRefundRequestItemViewModel
{
    public int RefundRequestId { get; set; }
    public int PaymentId { get; set; }
    public string ProviderReference { get; set; } = string.Empty;
    public string StudentName { get; set; } = string.Empty;
    public string CourseName { get; set; } = string.Empty;
    public string ModuleName { get; set; } = string.Empty;
    public string ReleaseType { get; set; } = "Progressive";
    public decimal AmountEgp { get; set; }
    public string Reason { get; set; } = string.Empty;
    /// <summary>Pending | Approved | Rejected</summary>
    public string Status { get; set; } = "Pending";
    public DateTime RequestedAt { get; set; }
    public DateTime? HoldExpires { get; set; }
    public bool IsWithinRefundWindow { get; set; }
}

public class AdminRefundRequestsViewModel
{
    public string? StatusFilter { get; set; } = "All";
    public List<AdminRefundRequestItemViewModel> Requests { get; set; } = new();
}

public class AdminPaymentItemViewModel
{
    public int PaymentId { get; set; }
    public string ProviderReference { get; set; } = string.Empty;
    public string StudentName { get; set; } = string.Empty;
    public string TeacherName { get; set; } = string.Empty;
    public string CourseName { get; set; } = string.Empty;
    public string ModuleName { get; set; } = string.Empty;
    public decimal AmountEgp { get; set; }
    public decimal TeacherShareEgp { get; set; }
    /// <summary>Approved | Pending | Denied</summary>
    public string Status { get; set; } = "Approved";
    public DateTime? HoldExpires { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class AdminPaymentsViewModel
{
    public string? StatusFilter { get; set; } = "All";
    public string? SearchReference { get; set; }
    public decimal TotalVolumeEgp { get; set; }
    public List<AdminPaymentItemViewModel> Transactions { get; set; } = new();
}

public class AdminTeacherPayoutItemViewModel
{
    public int TeacherId { get; set; }
    public string TeacherName { get; set; } = string.Empty;
    public decimal AvailableBalanceEgp { get; set; }
    public decimal OnHoldBalanceEgp { get; set; }
    public int CompletedPurchasesCount { get; set; }
    public int PendingRefundsCount { get; set; }
}

public class AdminPayoutMonitoringViewModel
{
    public decimal TotalAvailableEgp { get; set; }
    public decimal TotalOnHoldEgp { get; set; }
    public List<AdminTeacherPayoutItemViewModel> Teachers { get; set; } = new();
}
