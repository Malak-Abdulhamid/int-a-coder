namespace LearningPlatform.ViewModels.Shared;

public class ConfirmModalViewModel
{
    public string ModalId { get; set; } = "confirm-modal";
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string ConfirmText { get; set; } = "Confirm";
    public string CancelText { get; set; } = "Cancel";
    public bool IsDestructive { get; set; }
}
