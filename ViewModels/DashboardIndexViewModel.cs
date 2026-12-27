using FinanceTracker.Models;

namespace FinanceTracker.ViewModels;

public class DashboardIndexViewModel
{
    public List<Category> ExpenseCategories { get; set; } = [];
    public List<int> Years { get; set; } = [];
    public int CurrentYear { get; set; }
    public int CurrentMonth { get; set; }
}