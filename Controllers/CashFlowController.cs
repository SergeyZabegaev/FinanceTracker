using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using FinanceTracker.Data;
using FinanceTracker.Models;
using FinanceTracker.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FinanceTracker.Controllers;

[Authorize]
public class CashFlowController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public CashFlowController(ApplicationDbContext context,
                              UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    // GET: CashFlow
    public IActionResult Index()
    {
        var today = DateTime.Today;
        var years = Enumerable.Range(today.Year - 2, 4)
            .OrderByDescending(y => y)
            .ToList();

        var vm = new CashFlowIndexViewModel
        {
            Years = years,
            CurrentYear = today.Year,
            CurrentMonth = today.Month
        };

        return View(vm);
    }

    // GET: CashFlow/GetCashFlow
    // Приоритет параметров:
    //  1) fromYear + toYear -> по месяцам за диапазон лет
    //  2) yearsCount (2/3/5/…) -> по месяцам за последние N лет (включая текущий год)
    //  3) year + month -> по дням выбранного месяца
    //  4) year без month -> по месяцам выбранного года
    //  5) без параметров -> текущий год по месяцам
    [HttpGet]
    public async Task<IActionResult> GetCashFlow(
        int? year,
        int? month,
        int? fromYear,
        int? toYear,
        int? yearsCount)
    {
        var userId = _userManager.GetUserId(User);
        var today = DateTime.Today;

        var query = _context.Transactions
            .Where(t => t.UserId == userId
                        && (t.Type == TransactionType.Income || t.Type == TransactionType.Expense));

        var labels = new List<string>();
        var incomes = new List<decimal>();
        var expenses = new List<decimal>();

        // 1) Диапазон лет
        if (fromYear.HasValue && toYear.HasValue)
        {
            var fy = Math.Min(fromYear.Value, toYear.Value);
            var ty = Math.Max(fromYear.Value, toYear.Value);

            var start = new DateTime(fy, 1, 1);
            var end = new DateTime(ty + 1, 1, 1);

            var raw = await query
                .Where(t => t.Date >= start && t.Date < end)
                .Select(t => new { t.Date, t.Type, t.Amount })
                .ToListAsync();

            var data = raw.Select(x => (x.Date, x.Type, x.Amount)).ToList();
            BuildMonthlySeries(data, start, end, labels, incomes, expenses);
        }
        // 2) N лет
        else if (yearsCount.HasValue && yearsCount.Value > 0)
        {
            var n = Math.Clamp(yearsCount.Value, 1, 20);
            var startYear = today.Year - n + 1;

            var start = new DateTime(startYear, 1, 1);
            var end = new DateTime(today.Year + 1, 1, 1);

            var raw = await query
                .Where(t => t.Date >= start && t.Date < end)
                .Select(t => new { t.Date, t.Type, t.Amount })
                .ToListAsync();

            var data = raw.Select(x => (x.Date, x.Type, x.Amount)).ToList();
            BuildMonthlySeries(data, start, end, labels, incomes, expenses);
        }
        // 3) Месяц + год -> по дням
        else if (year.HasValue && month.HasValue)
        {
            var start = new DateTime(year.Value, month.Value, 1);
            var end = start.AddMonths(1);
            var daysInMonth = DateTime.DaysInMonth(year.Value, month.Value);

            var raw = await query
                .Where(t => t.Date >= start && t.Date < end)
                .Select(t => new { t.Date, t.Type, t.Amount })
                .ToListAsync();

            for (int d = 1; d <= daysInMonth; d++)
            {
                var day = new DateTime(year.Value, month.Value, d);
                var dayData = raw.Where(x => x.Date.Date == day);

                labels.Add(d.ToString());
                incomes.Add(dayData.Where(x => x.Type == TransactionType.Income).Sum(x => x.Amount));
                expenses.Add(dayData.Where(x => x.Type == TransactionType.Expense).Sum(x => x.Amount));
            }
        }
        // 4) Год (без месяца) -> по месяцам
        else if (year.HasValue)
        {
            var start = new DateTime(year.Value, 1, 1);
            var end = start.AddYears(1);

            var raw = await query
                .Where(t => t.Date >= start && t.Date < end)
                .Select(t => new { t.Date, t.Type, t.Amount })
                .ToListAsync();

            var data = raw.Select(x => (x.Date, x.Type, x.Amount)).ToList();
            BuildMonthlySeries(data, start, end, labels, incomes, expenses);
        }
        // 5) По умолчанию — текущий год по месяцам
        else
        {
            var start = new DateTime(today.Year, 1, 1);
            var end = start.AddYears(1);

            var raw = await query
                .Where(t => t.Date >= start && t.Date < end)
                .Select(t => new { t.Date, t.Type, t.Amount })
                .ToListAsync();

            var data = raw.Select(x => (x.Date, x.Type, x.Amount)).ToList();
            BuildMonthlySeries(data, start, end, labels, incomes, expenses);
        }

        var totalIncome = incomes.Sum();
        var totalExpense = expenses.Sum();
        var balance = totalIncome - totalExpense;

        return Json(new
        {
            labels,
            incomes,
            expenses,
            totalIncome,
            totalExpense,
            balance
        });
    }

    /// <summary>
    /// Строит непрерывный ряд по месяцам от start до end (не включая end).
    /// </summary>
    private static void BuildMonthlySeries(
        List<(DateTime Date, TransactionType Type, decimal Amount)> data,
        DateTime start,
        DateTime end,
        List<string> labels,
        List<decimal> incomes,
        List<decimal> expenses)
    {
        var grouped = data
            .GroupBy(t => new { t.Date.Year, t.Date.Month })
            .ToDictionary(
                g => (g.Key.Year, g.Key.Month),
                g => new
                {
                    Income = g.Where(x => x.Type == TransactionType.Income).Sum(x => x.Amount),
                    Expense = g.Where(x => x.Type == TransactionType.Expense).Sum(x => x.Amount)
                });

        var cur = new DateTime(start.Year, start.Month, 1);
        while (cur < end)
        {
            grouped.TryGetValue((cur.Year, cur.Month), out var item);

            labels.Add(cur.ToString("MMM yyyy"));
            incomes.Add(item?.Income ?? 0m);
            expenses.Add(item?.Expense ?? 0m);

            cur = cur.AddMonths(1);
        }
    }
}