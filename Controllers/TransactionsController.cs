using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using FinanceTracker.Data;
using FinanceTracker.Models;
using FinanceTracker.Services;
using FinanceTracker.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text;

namespace FinanceTracker.Controllers;

[Authorize]
public class TransactionsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly TransactionQueryService _queryService;
    private readonly TransactionService _transactionService;
    private readonly TransferService _transferService;
    private readonly CsvExportService _csvService;
    private readonly AccountService _accountService;

    public TransactionsController(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager,
        TransactionQueryService queryService,
        TransactionService transactionService,
        TransferService transferService,
        CsvExportService csvService,
        AccountService accountService)
    {
        _context = context;
        _userManager = userManager;
        _queryService = queryService;
        _transactionService = transactionService;
        _transferService = transferService;
        _csvService = csvService;
        _accountService = accountService;
    }

    // GET: Transactions
    public async Task<IActionResult> Index(
        DateTime? startDate,
        DateTime? endDate,
        string? typeFilter,
        int? tagFilter,
        string? search,
        int? categoryFilter,
        decimal? minAmount,
        decimal? maxAmount,
        int? year,
        int page = 1,
        int pageSize = 20)
    {
        var userId = _userManager.GetUserId(User);
        await _accountService.EnsureDefaultAccountsAsync(userId);

        if (year.HasValue)
        {
            var m = startDate?.Month ?? DateTime.Today.Month;
            startDate = new DateTime(year.Value, m, 1);
            endDate = new DateTime(year.Value, m, DateTime.DaysInMonth(year.Value, m));
        }

        var vm = await _queryService.GetIndexAsync(
            userId, startDate, endDate, typeFilter, tagFilter,
            search, categoryFilter, minAmount, maxAmount, page, pageSize);

        return View(vm);
    }

    // GET: Transactions/Create
    public async Task<IActionResult> Create()
    {
        var userId = _userManager.GetUserId(User);
        await _accountService.EnsureDefaultAccountsAsync(userId);
        await PopulateLookupsAsync(userId);
        return View();
    }

    // POST: Transactions/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("Amount,Date,Type,CategoryId,Description,AccountId,ToAccountId")] Transaction transaction,
        int[]? tagIds)
    {
        var userId = _userManager.GetUserId(User);

        var (success, error) = await _transactionService.CreateAsync(userId, transaction, tagIds);
        if (!success)
        {
            ModelState.AddModelError("", error ?? "Ошибка сохранения");
            await PopulateLookupsAsync(userId);
            return View(transaction);
        }

        return RedirectToAction(nameof(Index));
    }

    // GET: Transactions/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();
        var userId = _userManager.GetUserId(User);
        await _accountService.EnsureDefaultAccountsAsync(userId);

        var transaction = await _transactionService.GetForEditAsync(userId, id.Value);
        if (transaction == null) return NotFound();

        await PopulateLookupsAsync(userId);

        ViewBag.SelectedTagIds = transaction.TransactionTags
            .Select(tt => tt.TagId)
            .ToList();

        return View(transaction);
    }

    // POST: Transactions/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id,
        [Bind("Id,Amount,Date,Type,CategoryId,Description,AccountId,ToAccountId")] Transaction transaction,
        int[]? tagIds)
    {
        var userId = _userManager.GetUserId(User);

        var (success, error, notFound) =
            await _transactionService.UpdateAsync(userId, id, transaction, tagIds);

        if (notFound) return NotFound();

        if (!success)
        {
            ModelState.AddModelError("", error ?? "Ошибка сохранения");
            await PopulateLookupsAsync(userId);
            ViewBag.SelectedTagIds = tagIds?.ToList() ?? new List<int>();
            return View(transaction);
        }

        return RedirectToAction(nameof(Index));
    }

    // POST: Transactions/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var userId = _userManager.GetUserId(User);
        await _transactionService.DeleteAsync(userId, id);
        return RedirectToAction(nameof(Index));
    }

    // GET: Transactions/ExportCsv
    public async Task<IActionResult> ExportCsv(
        DateTime? startDate,
        DateTime? endDate,
        string? typeFilter,
        int? tagFilter,
        string? search,
        int? categoryFilter,
        decimal? minAmount,
        decimal? maxAmount)
    {
        startDate ??= new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);
        endDate ??= DateTime.Now;

        var userId = _userManager.GetUserId(User);

        var query = _queryService.BuildBaseQuery(
            userId, startDate.Value, endDate.Value,
            typeFilter, tagFilter, search, categoryFilter, minAmount, maxAmount)
            .Include(t => t.Account)
            .Include(t => t.ToAccount)
            .Include(t => t.TransactionTags)
            .ThenInclude(tt => tt.Tag);

        var transactions = await query
            .OrderByDescending(t => t.Date)
            .ThenByDescending(t => t.Id)
            .ToListAsync();

        var bytes = _csvService.BuildCsv(transactions);
        var fileName = $"transactions_{startDate:yyyyMMdd}_{endDate:yyyyMMdd}.csv";

        return File(bytes, "text/csv; charset=utf-8", fileName);
    }

    // POST: Transactions/QuickTransfer
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> QuickTransfer(decimal amount, string direction)
    {
        var userId = _userManager.GetUserId(User);

        var (success, error) = await _transferService.QuickTransferAsync(userId, amount, direction);
        if (!success)
        {
            TempData["ErrorMessage"] = error ?? "Ошибка перевода";
            return RedirectToAction(nameof(Index));
        }

        TempData["SuccessMessage"] = direction == "ToSavings"
            ? $"Сбережения пополнены на {amount:C}"
            : $"Со сбережений снято {amount:C}";

        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateLookupsAsync(string userId)
    {
        ViewBag.Categories = await _context.Categories
            .Where(c => c.UserId == userId || c.UserId == null)
            .ToListAsync();

        ViewBag.Tags = await _context.Tags
            .Where(t => t.UserId == userId)
            .OrderBy(t => t.Name)
            .ToListAsync();

        ViewBag.Accounts = await _context.Accounts
            .Where(a => a.UserId == userId && !a.IsClosed)
            .OrderBy(a => a.Type).ThenBy(a => a.Name)
            .ToListAsync();
    }
}