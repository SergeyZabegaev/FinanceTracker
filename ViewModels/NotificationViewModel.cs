namespace FinanceTracker.ViewModels;

public class NotificationViewModel
{
    public string Key { get; set; } = string.Empty;
    public string Text { get; set; } = string.Empty;
    public string Level { get; set; } = "info";   // info / warning / danger / success
    public string Url { get; set; } = string.Empty;
    public string Icon { get; set; } = "🔔";
}