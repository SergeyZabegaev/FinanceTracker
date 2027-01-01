// NotificationService
// Уведомления: бюджеты (перерасход/близко) + цели (достигнута/близко).
// Сбережения — через AccountService (сумма по Savings-счетам).

using FinanceTracker.Data;
using FinanceTracker.Models;
using FinanceTracker.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace FinanceTracker.Services;

public class NotificationService
{
    private readonly ApplicationDbContext _context;
    private readonly AccountService _accountService;

    public NotificationService(ApplicationDbContext context, AccountService accountService)
    {
        _context = context;
        _accountService = accountService;
    }

    public async Task<List<NotificationViewModel>> GetForUserAsync(string userId)
    {
        var result = new List<NotificationViewModel>();
        var today = DateTime.Today;

        // --- Бюджеты текущего месяца ---
        var budgets = await _context.Budgets
            .Include(b => b.Category)
            .Where(b => b.UserId == userId
                        && b.Year == today.Year
                        && b.Month == today.Month)
            .ToListAsync();

        if (budgets.Any())
        {
            var start = new DateTime(today.Year, today.Month, 1);
            var end = start.AddMonths(1);

            var categoryIds = budgets.Select(b => b.CategoryId).ToList();

            var rawExpenses = await _context.Transactions
                .Where(t => t.UserId == userId
                            && t.Type == TransactionType.Expense
                            && t.Date >= start && t.Date < end
                            && t.CategoryId != null
                            && categoryIds.Contains(t.CategoryId.Value))
                .Select(t => new { CategoryId = t.CategoryId!.Value, t.Amount })
                .ToListAsync();

            var spentByCategory = rawExpenses
                .GroupBy(t => t.CategoryId)
                .ToDictionary(g => g.Key, g => g.Sum(x => x.Amount));

            foreach (var b in budgets)
            {
                var spent = spentByCategory.GetValueOrDefault(b.CategoryId, 0m);
                var limit = b.MonthlyLimit;
                if (limit <= 0) continue;

                var percent = (int)Math.Round(spent / limit * 100m, MidpointRounding.AwayFromZero);
                var catName = b.Category?.Name ?? "Без категории";

                if (spent > limit)
                {
                    result.Add(new NotificationViewModel
                    {
                        Key = $"budget-over-{b.Id}-{today:yyyy-MM}",
                        Text = $"Перерасход бюджета «{catName}»: {spent:C} из {limit:C}",
                        Level = "danger",
                        Url = $"/Budgets?year={today.Year}&month={today.Month}",
                        Icon = "⚠️"
                    });
                }
                else if (percent >= 80)
                {
                    result.Add(new NotificationViewModel
                    {
                        Key = $"budget-warn-{b.Id}-{today:yyyy-MM}",
                        Text = $"Близко к лимиту «{catName}»: {percent}% ({spent:C} из {limit:C})",
                        Level = "warning",
                        Url = $"/Budgets?year={today.Year}&month={today.Month}",
                        Icon = "🟡"
                    });
                }
            }
        }

        // --- Цели накоплений ---
        var totalSavings = await _accountService.GetSavingsTotalAsync(userId);

        var goals = await _context.SavingsGoals
            .Where(g => g.UserId == userId)
            .OrderBy(g => g.Deadline ?? DateTime.MaxValue)
            .ToListAsync();

        foreach (var g in goals)
        {
            if (g.TargetAmount <= 0) continue;

            var saved = totalSavings;
            var percent = (int)Math.Round(Math.Min(saved, g.TargetAmount) / g.TargetAmount * 100m,
                MidpointRounding.AwayFromZero);

            if (saved >= g.TargetAmount)
            {
                result.Add(new NotificationViewModel
                {
                    Key = $"goal-done-{g.Id}",
                    Text = $"Цель достигнута: «{g.Name}» ({g.TargetAmount:C})",
                    Level = "success",
                    Url = "/Savings",
                    Icon = "🎉"
                });
            }
            else if (percent >= 80)
            {
                result.Add(new NotificationViewModel
                {
                    Key = $"goal-warn-{g.Id}",
                    Text = $"Близко к цели «{g.Name}»: {percent}% ({saved:C} из {g.TargetAmount:C})",
                    Level = "info",
                    Url = "/Savings",
                    Icon = "🎯"
                });
            }
        }

        var order = new Dictionary<string, int>
        {
            ["danger"] = 0,
            ["warning"] = 1,
            ["info"] = 2,
            ["success"] = 3
        };

        return result
            .OrderBy(n => order.GetValueOrDefault(n.Level, 99))
            .ToList();
    }
}