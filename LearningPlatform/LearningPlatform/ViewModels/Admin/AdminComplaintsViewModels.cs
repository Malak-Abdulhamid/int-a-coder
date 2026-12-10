using System.ComponentModel.DataAnnotations;

namespace LearningPlatform.ViewModels.Admin;

public class AdminComplaintItemViewModel
{
    public int TicketId { get; set; }
    public string Type { get; set; } = "Tech"; // Tech | Teacher | TeachingAssistant
    public string SubmitterName { get; set; } = string.Empty;
    public string? TargetPersonName { get; set; }
    public string Description { get; set; } = string.Empty;
    /// <summary>In Review | Waiting for Teacher Response | Resolved</summary>
    public string Status { get; set; } = "In Review";
    public DateTime CreatedAt { get; set; }
}

public class AdminComplaintsQueueViewModel
{
    public string? TypeFilter { get; set; } = "All";
    public string? StatusFilter { get; set; } = "All";
    public List<AdminComplaintItemViewModel> Tickets { get; set; } = new();
}

public class ComplaintInvestigationViewModel
{
    public int TicketId { get; set; }
    public string Type { get; set; } = "Teacher";
    public string TargetRole { get; set; } = "Teacher";
    public string SubmitterName { get; set; } = string.Empty;
    public string? TargetPersonName { get; set; }
    public string Description { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }

    [Required]
    [Display(Name = "Ticket status")]
    public string Status { get; set; } = "In Review";

    [StringLength(2000)]
    [Display(Name = "Resolution / investigation notes")]
    public string? ResolutionNotes { get; set; }
}
