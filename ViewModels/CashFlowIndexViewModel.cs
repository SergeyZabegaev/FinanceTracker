namespace FinanceTracker.ViewModels;

public class CashFlowIndexViewModel
{
    public List<int> Years { get; set; } = [];
    public int CurrentYear { get; set; }
    public int CurrentMonth { get; set; }
}