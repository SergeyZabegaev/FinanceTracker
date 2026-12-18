using FinanceTracker.Models;

namespace FinanceTracker.ViewModels;

public class ImportViewModel
{
    public List<ImportRow> Rows { get; set; } = new();
    public List<Category> Categories { get; set; } = new();
    public string? FileName { get; set; }
    public string? Error { get; set; }
}

public class ImportRow
{
    public int Index { get; set; }
    public bool Include { get; set; } = true;
    public DateTime Date { get; set; }
    public decimal Amount { get; set; }
    public TransactionType Type { get; set; }
    public string? Description { get; set; }

    // Выбранная категория (пользователь может изменить в предпросмотре)
    public int? CategoryId { get; set; }
}