using FinanceTracker.Models;

namespace FinanceTracker.ViewModels;

public class SavingsIndexViewModel
{
    public List<Transaction> Transfers { get; set; } = new();
    public decimal TotalSavings { get; set; }
    public decimal TotalToSavings { get; set; }
    public decimal TotalFromSavings { get; set; }

    // Цели накоплений
    public List<SavingsGoalItemViewModel> Goals { get; set; } = new();
}

public class SavingsGoalItemViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal TargetAmount { get; set; }
    public DateTime? Deadline { get; set; }
    public string? Description { get; set; }

    // Считается от общей суммы сбережений
    public decimal Saved { get; set; }

    public int Percent => TargetAmount <= 0
        ? 0
        : (int)Math.Round(Math.Min(Saved, TargetAmount) / TargetAmount * 100);

    public bool IsReached => Saved >= TargetAmount;

    public decimal Remaining => Math.Max(0, TargetAmount - Saved);

    // Дней до дедлайна (может быть отрицательным, если просрочено)
    public int? DaysLeft => Deadline.HasValue
        ? (int?)(Deadline.Value.Date - DateTime.Today).TotalDays
        : null;

    public string ProgressClass => IsReached ? "bg-success" : (Percent >= 80 ? "bg-warning" : "bg-info");
}