using FinanceTracker.Models;

namespace FinanceTracker.ViewModels;

public class DashboardIndexViewModel
{
    // Справочник расходных категорий для select
    public List<Category> ExpenseCategories { get; set; } = new();

    // Годы для select (например, текущий - 2 .. текущий + 1)
    public List<int> Years { get; set; } = new();

    // Текущий месяц/год (по умолчанию)
    public int CurrentYear { get; set; }
    public int CurrentMonth { get; set; }
}