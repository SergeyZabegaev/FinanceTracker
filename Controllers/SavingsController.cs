using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using FinanceTracker.Data;
using FinanceTracker.Models;
using FinanceTracker.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FinanceTracker.Controllers;

[Authorize]
public class SavingsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public SavingsController(ApplicationDbContext context,
                             UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    // GET: Savings
    public async Task<IActionResult> Index()
    {
        var userId = _userManager.GetUserId(User);

        var transfers = await _context.Transactions
            .Where(t => t.UserId == userId && t.Type == TransactionType.Transfer)
            .OrderByDescending(t => t.Date)
            .ThenByDescending(t => t.Id)
            .ToListAsync();

        var totalToSavings = transfers
            .Where(t => t.TransferDirection == TransferDirection.ToSavings)
            .Sum(t => t.Amount);

        var totalFromSavings = transfers
            .Where(t => t.TransferDirection == TransferDirection.FromSavings)
            .Sum(t => t.Amount);

        var goals = await _context.SavingsGoals
            .Where(g => g.UserId == userId)
            .OrderBy(g => g.Deadline ?? DateTime.MaxValue)
            .ToListAsync();

        var totalSavings = totalToSavings - totalFromSavings;

        var goalItems = goals.Select(g => new SavingsGoalItemViewModel
        {
            Id = g.Id,
            Name = g.Name,
            TargetAmount = g.TargetAmount,
            Deadline = g.Deadline,
            Description = g.Description,
            Saved = totalSavings
        }).ToList();

        var vm = new SavingsIndexViewModel
        {
            Transfers = transfers,
            TotalSavings = totalToSavings - totalFromSavings,
            TotalToSavings = totalToSavings,
            TotalFromSavings = totalFromSavings,
            Goals = goalItems
        };

        return View(vm);
    }

    // GET: Savings/GetMonthlySavings
    [HttpGet]
    public async Task<IActionResult> GetMonthlySavings()
    {
        var today = DateTime.Today;
        var start = new DateTime(today.Year, today.Month, 1).AddMonths(-11);
        var userId = _userManager.GetUserId(User);

        var raw = await _context.Transactions
            .Where(t => t.UserId == userId
                        && t.Type == TransactionType.Transfer
                        && t.Date >= start)
            .Select(t => new { t.Date, t.Amount, t.TransferDirection })
            .ToListAsync();

        var grouped = raw
            .GroupBy(t => new { t.Date.Year, t.Date.Month })
            .Select(g => new
            {
                Year = g.Key.Year,
                Month = g.Key.Month,
                Net = g.Where(x => x.TransferDirection == TransferDirection.ToSavings).Sum(x => x.Amount)
                    - g.Where(x => x.TransferDirection == TransferDirection.FromSavings).Sum(x => x.Amount)
            })
            .OrderBy(x => x.Year).ThenBy(x => x.Month)
            .ToList();

        var beforeStart = await _context.Transactions
            .Where(t => t.UserId == userId
                        && t.Type == TransactionType.Transfer
                        && t.Date < start)
            .Select(t => new { t.Amount, t.TransferDirection })
            .ToListAsync();

        decimal running = beforeStart
            .Where(x => x.TransferDirection == TransferDirection.ToSavings).Sum(x => x.Amount)
            - beforeStart
            .Where(x => x.TransferDirection == TransferDirection.FromSavings).Sum(x => x.Amount);

        var labels = new List<string>();
        var cumulative = new List<decimal>();

        for (int i = 0; i < 12; i++)
        {
            var d = start.AddMonths(i);
            var item = grouped.FirstOrDefault(x => x.Year == d.Year && x.Month == d.Month);
            running += item?.Net ?? 0m;

            labels.Add(d.ToString("MMM yyyy"));
            cumulative.Add(running);
        }

        return Json(new { labels, values = cumulative });
    }
}