using FinanceTracker.Models;

namespace FinanceTracker.ViewModels;

public class ImportViewModel
{
    public List<ImportRow> Rows { get; set; } = new();
    public List<Category> Categories { get; set; } = new();
    public string? FileName { get; set; }
    public string? Error { get; set; }
    public string? Warning { get; set; }
}

public class ImportRow
{
    public int Index { get; set; }
    public bool Include { get; set; } = true;
    public DateTime Date { get; set; }
    public decimal Amount { get; set; }
    public TransactionType Type { get; set; }
    public string? Description { get; set; }
    public int? CategoryId { get; set; }
}

/// <summary>
/// Строка, приходящая из формы предпросмотра. Amount принимается как string,
/// чтобы не зависеть от локали сервера (1500.50 / 1500,50 / 1 500,50).
/// </summary>
public class ImportRowInput
{
    public int Index { get; set; }
    public bool Include { get; set; }
    public DateTime Date { get; set; }
    public string? Amount { get; set; }
    public TransactionType Type { get; set; }
    public string? Description { get; set; }
    public int? CategoryId { get; set; }
}

public class ImportResultViewModel
{
    public int Created { get; set; }
    public int Skipped { get; set; }
    public List<string> SkipReasons { get; set; } = new();
    public Guid? BatchId { get; set; }
}