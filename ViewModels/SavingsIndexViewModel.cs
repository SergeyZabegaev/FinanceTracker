using FinanceTracker.Models;

namespace FinanceTracker.ViewModels;

public class SavingsIndexViewModel
{
    public List<Transaction> Transfers { get; set; } = new();
    public decimal TotalSavings { get; set; }
    public decimal TotalToSavings { get; set; }
    public decimal TotalFromSavings { get; set; }
}