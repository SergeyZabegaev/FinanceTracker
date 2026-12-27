using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using FinanceTracker.Data;
using FinanceTracker.Models;
using FinanceTracker.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FinanceTracker.Controllers;

[Authorize]
public class DashboardController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public DashboardController(ApplicationDbContext context,
                               UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    // GET: Dashboard
    public async Task<IActionResult> Index()
    {
        var userId = _userManager.GetUserId(User);

        var expenseCategories = await _context.Categories
            .Where(c => (c.UserId == userId || c.UserId == null)
                        && c.Type == TransactionType.Expense)
            .OrderBy(c => c.Name)
            .ToListAsync();

        var today = DateTime.Today;
        var years = Enumerable.Range(today.Year - 2, 4)
            .OrderByDescending(y => y)
            .ToList();

        var vm = new DashboardIndexViewModel
        {
            ExpenseCategories = expenseCategories,
            Years = years,
            CurrentYear = today.Year,
            CurrentMonth = today.Month
        };

        return View(vm);
    }

    // GET: Dashboard/GetKpi?year=2026&month=12&categoryId=3
    [HttpGet]
    public async Task<IActionResult> GetKpi(int? year, int? month, int? categoryId)
    {
        var userId = _userManager.GetUserId(User);

        // Текущий период
        DateTime start, end;
        bool hasPeriod = false;
        DateTime prevStart = default, prevEnd = default;

        if (month.HasValue && year.HasValue)
        {
            start = new DateTime(year.Value, month.Value, 1);
            end = start.AddMonths(1);
            prevStart = start.AddMonths(-1);
            prevEnd = start;
            hasPeriod = true;
        }
        else if (year.HasValue)
        {
            start = new DateTime(year.Value, 1, 1);
            end = start.AddYears(1);
            prevStart = start.AddYears(-1);
            prevEnd = start;
            hasPeriod = true;
        }
        else
        {
            var today = DateTime.Today;
            start = new DateTime(today.Year, today.Month, 1).AddMonths(-11);
            end = new DateTime(today.Year, today.Month, 1).AddMonths(1);
        }

        async Task<(decimal Income, decimal Expense, int Count)> LoadAsync(DateTime s, DateTime e)
        {
            var q = _context.Transactions
                .Where(t => t.UserId == userId && t.Date >= s && t.Date < e);

            if (categoryId.HasValue)
                q = q.Where(t => t.CategoryId == categoryId.Value);

            var raw = await q.Select(t => new { t.Type, t.Amount }).ToListAsync();

            var inc = raw.Where(x => x.Type == TransactionType.Income).Sum(x => x.Amount);
            var exp = raw.Where(x => x.Type == TransactionType.Expense).Sum(x => x.Amount);
            var cnt = raw.Count(x => x.Type == TransactionType.Income || x.Type == TransactionType.Expense);

            return (inc, exp, cnt);
        }

        var (income, expense, operationsCount) = await LoadAsync(start, end);

        var balance = income - expense;

        decimal savingsRate = 0m;
        if (income > 0)
        {
            savingsRate = Math.Round((income - expense) / income * 100m, 0, MidpointRounding.AwayFromZero);
        }

        string savingsRateClass;
        if (savingsRate <= 0m) savingsRateClass = "bg-danger";
        else if (savingsRate < 10m) savingsRateClass = "bg-warning";
        else savingsRateClass = "bg-success";

        var avgExpense = 0m;
        {
            var q = _context.Transactions
                .Where(t => t.UserId == userId
                            && t.Type == TransactionType.Expense
                            && t.Date >= start && t.Date < end);

            if (categoryId.HasValue)
                q = q.Where(t => t.CategoryId == categoryId.Value);

            var expRaw = await q.Select(t => t.Amount).ToListAsync();
            if (expRaw.Count > 0)
                avgExpense = Math.Round(expRaw.Sum() / expRaw.Count, 2);
        }

        // Сравнение с прошлым периодом
        decimal? incomeChange = null, expenseChange = null, balanceChange = null;

        if (hasPeriod)
        {
            var (prevIncome, prevExpense, _) = await LoadAsync(prevStart, prevEnd);
            var prevBalance = prevIncome - prevExpense;

            incomeChange = CalcChange(income, prevIncome);
            expenseChange = CalcChange(expense, prevExpense);
            balanceChange = CalcChange(balance, prevBalance);
        }

        return Json(new
        {
            income,
            expense,
            balance,
            savingsRate,
            savingsRateClass,
            operationsCount,
            averageExpense = avgExpense,
            incomeChange,
            expenseChange,
            balanceChange
        });
    }

    // Процент изменения к прошлому периоду. null, если прошлый = 0.
    private static decimal? CalcChange(decimal current, decimal previous)
    {
        if (previous == 0m)
        {
            return current == 0m ? 0m : null;
        }

        return Math.Round((current - previous) / Math.Abs(previous) * 100m, 0, MidpointRounding.AwayFromZero);
    }

    // GET: Dashboard/GetMonthlyData?year=2026&month=12&categoryId=3
    // Если month задан -> по дням выбранного месяца.
    // Если month не задан, year задан -> по месяцам выбранного года.
    // Если оба не заданы -> по месяцам последних 12 месяцев.
    [HttpGet]
    public async Task<IActionResult> GetMonthlyData(int? year, int? month, int? categoryId)
    {
        var userId = _userManager.GetUserId(User);

        var query = _context.Transactions
            .Where(t => t.UserId == userId);

        if (categoryId.HasValue)
        {
            query = query.Where(t => t.CategoryId == categoryId.Value);
        }

        if (month.HasValue && year.HasValue)
        {
            // По дням месяца
            var start = new DateTime(year.Value, month.Value, 1);
            var end = start.AddMonths(1);
            var daysInMonth = DateTime.DaysInMonth(year.Value, month.Value);

            var raw = await query
                .Where(t => t.Date >= start && t.Date < end)
                .Select(t => new { t.Date, t.Type, t.Amount })
                .ToListAsync();

            var labels = new List<string>();
            var incomes = new List<decimal>();
            var expenses = new List<decimal>();

            for (int d = 1; d <= daysInMonth; d++)
            {
                var day = new DateTime(year.Value, month.Value, d);
                var dayData = raw.Where(x => x.Date.Date == day);

                labels.Add(d.ToString());
                incomes.Add(dayData.Where(x => x.Type == TransactionType.Income).Sum(x => x.Amount));
                expenses.Add(dayData.Where(x => x.Type == TransactionType.Expense).Sum(x => x.Amount));
            }

            return Json(new { labels, incomes, expenses });
        }
        else
        {
            // По месяцам (12 месяцев выбранного года или последних 12)
            DateTime start;
            if (year.HasValue)
            {
                start = new DateTime(year.Value, 1, 1);
            }
            else
            {
                var today = DateTime.Today;
                start = new DateTime(today.Year, today.Month, 1).AddMonths(-11);
            }

            var end = start.AddMonths(12);

            var raw = await query
                .Where(t => t.Date >= start && t.Date < end)
                .Select(t => new { t.Date, t.Type, t.Amount })
                .ToListAsync();

            var grouped = raw
                .GroupBy(t => new { t.Date.Year, t.Date.Month })
                .Select(g => new
                {
                    g.Key.Year,
                    g.Key.Month,
                    Income = g.Where(x => x.Type == TransactionType.Income).Sum(x => x.Amount),
                    Expense = g.Where(x => x.Type == TransactionType.Expense).Sum(x => x.Amount)
                })
                .ToList();

            var labels = new List<string>();
            var incomes = new List<decimal>();
            var expenses = new List<decimal>();

            for (int i = 0; i < 12; i++)
            {
                var d = start.AddMonths(i);
                var item = grouped.FirstOrDefault(x => x.Year == d.Year && x.Month == d.Month);

                labels.Add(d.ToString("MMM yyyy"));
                incomes.Add(item?.Income ?? 0m);
                expenses.Add(item?.Expense ?? 0m);
            }

            return Json(new { labels, incomes, expenses });
        }
    }

    // GET: Dashboard/GetExpensesByCategory?year=2026&month=12&categoryId=3
    [HttpGet]
    public async Task<IActionResult> GetExpensesByCategory(int? year, int? month, int? categoryId)
    {
        var userId = _userManager.GetUserId(User);

        var query = _context.Transactions
            .Where(t => t.UserId == userId
                        && t.Type == TransactionType.Expense);

        // Период
        DateTime start, end;
        if (month.HasValue && year.HasValue)
        {
            start = new DateTime(year.Value, month.Value, 1);
            end = start.AddMonths(1);
        }
        else if (year.HasValue)
        {
            start = new DateTime(year.Value, 1, 1);
            end = start.AddYears(1);
        }
        else
        {
            var today = DateTime.Today;
            start = new DateTime(today.Year, today.Month, 1).AddMonths(-11);
            end = new DateTime(today.Year, today.Month, 1).AddMonths(1);
        }

        query = query.Where(t => t.Date >= start && t.Date < end);

        if (categoryId.HasValue)
        {
            query = query.Where(t => t.CategoryId == categoryId.Value);
        }

        var raw = await query
            .Select(t => new { t.CategoryId, t.Amount, CategoryName = t.Category!.Name })
            .ToListAsync();

        var grouped = raw
            .GroupBy(t => new { t.CategoryId, t.CategoryName })
            .Select(g => new
            {
                Category = g.Key.CategoryName ?? "Без категории",
                Sum = g.Sum(x => x.Amount)
            })
            .OrderByDescending(x => x.Sum)
            .ToList();

        return Json(new
        {
            labels = grouped.Select(x => x.Category).ToList(),
            values = grouped.Select(x => x.Sum).ToList()
        });
    }

    // GET: Dashboard/GetTopExpenseCategories?year=2026&month=12
    [HttpGet]
    public async Task<IActionResult> GetTopExpenseCategories(int? year, int? month)
    {
        var userId = _userManager.GetUserId(User);

        var query = _context.Transactions
            .Where(t => t.UserId == userId
                        && t.Type == TransactionType.Expense);

        DateTime start, end;
        if (month.HasValue && year.HasValue)
        {
            start = new DateTime(year.Value, month.Value, 1);
            end = start.AddMonths(1);
        }
        else if (year.HasValue)
        {
            start = new DateTime(year.Value, 1, 1);
            end = start.AddYears(1);
        }
        else
        {
            var today = DateTime.Today;
            start = new DateTime(today.Year, today.Month, 1).AddMonths(-11);
            end = new DateTime(today.Year, today.Month, 1).AddMonths(1);
        }

        query = query.Where(t => t.Date >= start && t.Date < end);

        var raw = await query
            .Select(t => new { t.Amount, CategoryName = t.Category!.Name })
            .ToListAsync();

        var top5 = raw
            .GroupBy(t => t.CategoryName)
            .Select(g => new
            {
                Category = g.Key ?? "Без категории",
                Sum = g.Sum(x => x.Amount)
            })
            .OrderByDescending(x => x.Sum)
            .Take(5)
            .ToList();

        return Json(new
        {
            labels = top5.Select(x => x.Category).ToList(),
            values = top5.Select(x => x.Sum).ToList()
        });
    }
}