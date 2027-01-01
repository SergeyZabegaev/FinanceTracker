using FinanceTracker.Models;

namespace FinanceTracker.ViewModels;

public class TransactionsIndexViewModel
{
    public List<Transaction> Transactions { get; set; } = new();
    public List<Category> Categories { get; set; } = new();
    public List<Tag> Tags { get; set; } = new();
    public List<SavedFilter> SavedFilters { get; set; } = [];

    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public string? TypeFilter { get; set; }
    public int? TagFilter { get; set; }

    // Новые фильтры
    public string? Search { get; set; }
    public int? CategoryFilter { get; set; }
    public decimal? MinAmount { get; set; }
    public decimal? MaxAmount { get; set; }

    // Итоги за весь период
    public decimal TotalIncome { get; set; }
    public decimal TotalExpense { get; set; }

    // Текущий баланс (сумма по не закрытым счетам, без Credit)
    public decimal CurrentBalance { get; set; }
    // Сбережения (сумма по Savings-счетам)
    public decimal TotalSavings { get; set; }

    public decimal Balance => CurrentBalance; // для совместимости с представлением (или используйте CurrentBalance)

    // Пагинация
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public int TotalCount { get; set; }
    public int TotalPages => TotalCount == 0
        ? 1
        : (int)Math.Ceiling(TotalCount / (double)PageSize);

    public bool HasPrevious => Page > 1;
    public bool HasNext => Page < TotalPages;
}