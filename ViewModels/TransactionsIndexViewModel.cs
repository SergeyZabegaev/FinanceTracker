using FinanceTracker.Models;

namespace FinanceTracker.ViewModels;

public class TransactionsIndexViewModel
{
    public List<Transaction> Transactions { get; set; } = new();
    public List<Category> Categories { get; set; } = new();

    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public string? TypeFilter { get; set; }

    public List<Tag> Tags { get; set; } = new();
    public int? TagFilter { get; set; }

    // Итоги за весь период
    public decimal TotalIncome { get; set; }
    public decimal TotalExpense { get; set; }
    public decimal TotalTransfersToSavings { get; set; }
    public decimal TotalTransfersFromSavings { get; set; }

    // Накопления на сберегательном счёте
    public decimal TotalSavings => TotalTransfersToSavings - TotalTransfersFromSavings;

    // Баланс основного счёта: доходы − расходы − пополнения + снятия
    public decimal Balance => TotalIncome - TotalExpense - TotalTransfersToSavings + TotalTransfersFromSavings;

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
