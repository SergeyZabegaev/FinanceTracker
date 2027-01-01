using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using FinanceTracker.Data;
using FinanceTracker.Models;
using FinanceTracker.ViewModels;
using FinanceTracker.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FinanceTracker.Controllers;

[Authorize]
public class SavingsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly AccountService _accountService;

    public SavingsController(ApplicationDbContext context,
                             UserManager<ApplicationUser> userManager,
                             AccountService accountService)
    {
        _context = context;
        _userManager = userManager;
        _accountService = accountService;
    }

    // GET: Savings
    public async Task<IActionResult> Index()
    {
        var userId = _userManager.GetUserId(User);
        await _accountService.EnsureDefaultAccountsAsync(userId);

        var savingsAccounts = await _context.Accounts
            .Where(a => a.UserId == userId && a.Type == AccountType.Savings)
            .ToListAsync();

        var savingsIds = savingsAccounts.Select(a => a.Id).ToList();

        // История переводов (Transfer), связанных со сберегательными счетами
        var transfers = await _context.Transactions
            .Where(t => t.UserId == userId
                        && t.Type == TransactionType.Transfer
                        && (savingsIds.Contains(t.AccountId)
                            || (t.ToAccountId != null && savingsIds.Contains(t.ToAccountId.Value))))
            .Include(t => t.Account)
            .Include(t => t.ToAccount)
            .OrderByDescending(t => t.Date)
            .ThenByDescending(t => t.Id)
            .ToListAsync();

        var totalSavings = await _accountService.GetSavingsTotalAsync(userId);

        var totalToSavings = transfers
            .Where(t => t.ToAccountId != null && savingsIds.Contains(t.ToAccountId.Value))
            .Sum(t => t.Amount);

        var totalFromSavings = transfers
            .Where(t => savingsIds.Contains(t.AccountId))
            .Sum(t => t.Amount);

        // Цели
        var goals = await _context.SavingsGoals
            .Where(g => g.UserId == userId)
            .OrderBy(g => g.Deadline ?? DateTime.MaxValue)
            .ToListAsync();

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
            TotalSavings = totalSavings,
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

        var savingsAccounts = await _context.Accounts
            .Where(a => a.UserId == userId && a.Type == AccountType.Savings)
            .Select(a => a.Id)
            .ToListAsync();

        var savingsIds = savingsAccounts.ToList();

        // Все переводы по сберегательным счетам (для начального остатка и динамики)
        var allTransfers = await _context.Transactions
            .Where(t => t.UserId == userId
                        && t.Type == TransactionType.Transfer
                        && (savingsIds.Contains(t.AccountId)
                            || (t.ToAccountId != null && savingsIds.Contains(t.ToAccountId.Value))))
            .Select(t => new { t.Date, t.Amount, t.AccountId, t.ToAccountId })
            .ToListAsync();

        decimal running = allTransfers
            .Where(t => t.Date < start)
            .Sum(t => (t.ToAccountId != null && savingsIds.Contains(t.ToAccountId.Value) ? t.Amount : 0m)
                    - (savingsIds.Contains(t.AccountId) ? t.Amount : 0m));

        var labels = new List<string>();
        var cumulative = new List<decimal>();

        for (int i = 0; i < 12; i++)
        {
            var d = start.AddMonths(i);
            var monthStart = new DateTime(d.Year, d.Month, 1);
            var monthEnd = monthStart.AddMonths(1);

            var monthTransfers = allTransfers
                .Where(t => t.Date >= monthStart && t.Date < monthEnd)
                .ToList();

            var net = monthTransfers.Sum(t =>
                (t.ToAccountId != null && savingsIds.Contains(t.ToAccountId.Value) ? t.Amount : 0m)
                - (savingsIds.Contains(t.AccountId) ? t.Amount : 0m));

            running += net;

            labels.Add(d.ToString("MMM yyyy"));
            cumulative.Add(running);
        }

        return Json(new { labels, values = cumulative });
    }
}