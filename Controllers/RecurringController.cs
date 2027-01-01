using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using FinanceTracker.Data;
using FinanceTracker.Models;
using FinanceTracker.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace FinanceTracker.Controllers;

[Authorize]
public class RecurringController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly AccountService _accountService;

    public RecurringController(ApplicationDbContext context,
                               UserManager<ApplicationUser> userManager,
                               AccountService accountService)
    {
        _context = context;
        _userManager = userManager;
        _accountService = accountService;
    }

    // GET: Recurring
    public async Task<IActionResult> Index()
    {
        var userId = _userManager.GetUserId(User);
        await _accountService.EnsureDefaultAccountsAsync(userId);

        var items = await _context.RecurringTransactions
            .Include(r => r.Category)
            .Include(r => r.Account)
            .Include(r => r.ToAccount)
            .Where(r => r.UserId == userId)
            .OrderByDescending(r => r.IsActive)
            .ThenBy(r => r.NextDate)
            .ToListAsync();

        return View(items);
    }

    // GET: Recurring/Create
    public async Task<IActionResult> Create()
    {
        var userId = _userManager.GetUserId(User);
        await _accountService.EnsureDefaultAccountsAsync(userId);
        await PopulateLookupsAsync(userId);

        var main = await _accountService.GetDefaultAccountAsync(userId);

        return View(new RecurringTransaction
        {
            StartDate = DateTime.Today,
            NextDate = DateTime.Today,
            Recurrence = RecurrenceType.Monthly,
            AccountId = main?.Id ?? 0
        });
    }

    // POST: Recurring/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("Amount,Type,CategoryId,Description,AccountId,ToAccountId,Recurrence,DayOfPeriod,StartDate,EndDate,IsActive")] RecurringTransaction rec)
    {
        var userId = _userManager.GetUserId(User);

        await ValidateRecurringAsync(userId, rec);

        if (ModelState.IsValid)
        {
            rec.UserId = userId;
            rec.NextDate = rec.StartDate;
            _context.Add(rec);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        await PopulateLookupsAsync(userId);
        return View(rec);
    }

    // GET: Recurring/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();
        var userId = _userManager.GetUserId(User);

        var rec = await _context.RecurringTransactions
            .FirstOrDefaultAsync(r => r.Id == id && r.UserId == userId);
        if (rec == null) return NotFound();

        await PopulateLookupsAsync(userId);
        return View(rec);
    }

    // POST: Recurring/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id,
        [Bind("Id,Amount,Type,CategoryId,Description,AccountId,ToAccountId,Recurrence,DayOfPeriod,StartDate,EndDate,IsActive")] RecurringTransaction rec)
    {
        if (id != rec.Id) return NotFound();

        var userId = _userManager.GetUserId(User);
        var existing = await _context.RecurringTransactions
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == id && r.UserId == userId);
        if (existing == null) return NotFound();

        await ValidateRecurringAsync(userId, rec);

        if (ModelState.IsValid)
        {
            rec.UserId = userId;
            rec.NextDate = existing.NextDate; // сохраняем текущую следующую дату
            _context.Update(rec);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        await PopulateLookupsAsync(userId);
        return View(rec);
    }

    // POST: Recurring/ToggleActive/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(int id)
    {
        var userId = _userManager.GetUserId(User);
        var rec = await _context.RecurringTransactions
            .FirstOrDefaultAsync(r => r.Id == id && r.UserId == userId);
        if (rec == null) return NotFound();

        rec.IsActive = !rec.IsActive;
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    // POST: Recurring/RunNow/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RunNow(int id)
    {
        var userId = _userManager.GetUserId(User);
        var rec = await _context.RecurringTransactions
            .FirstOrDefaultAsync(r => r.Id == id && r.UserId == userId);
        if (rec == null) return NotFound();

        var tx = new Transaction
        {
            Amount = rec.Amount,
            Date = DateTime.Today,
            Type = rec.Type,
            CategoryId = rec.CategoryId,
            Description = rec.Description,
            UserId = userId,
            AccountId = rec.AccountId,
            ToAccountId = rec.ToAccountId,
            RecurringTransactionId = rec.Id
        };
        _context.Transactions.Add(tx);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = $"Создана транзакция по шаблону «{rec.Description ?? rec.Category?.Name}»";
        return RedirectToAction(nameof(Index));
    }

    // POST: Recurring/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var userId = _userManager.GetUserId(User);
        var rec = await _context.RecurringTransactions
            .FirstOrDefaultAsync(r => r.Id == id && r.UserId == userId);
        if (rec != null)
        {
            _context.RecurringTransactions.Remove(rec);
            await _context.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Index));
    }

    private async Task ValidateRecurringAsync(string userId, RecurringTransaction rec)
    {
        // Проверка счёта
        var account = await _context.Accounts
            .FirstOrDefaultAsync(a => a.Id == rec.AccountId && a.UserId == userId && !a.IsClosed);
        if (account == null)
            ModelState.AddModelError(nameof(RecurringTransaction.AccountId), "Счёт недоступен");

        if (rec.Type == TransactionType.Transfer)
        {
            if (!rec.ToAccountId.HasValue)
                ModelState.AddModelError(nameof(RecurringTransaction.ToAccountId), "Выберите счёт-получатель");
            else if (rec.ToAccountId == rec.AccountId)
                ModelState.AddModelError(nameof(RecurringTransaction.ToAccountId), "Счёт-источник и счёт-получатель не должны совпадать");
            else
            {
                var toAccount = await _context.Accounts
                    .FirstOrDefaultAsync(a => a.Id == rec.ToAccountId.Value && a.UserId == userId && !a.IsClosed);
                if (toAccount == null)
                    ModelState.AddModelError(nameof(RecurringTransaction.ToAccountId), "Счёт-получатель недоступен");
            }

            rec.CategoryId = null;
        }
        else
        {
            if (rec.CategoryId == null)
                ModelState.AddModelError(nameof(RecurringTransaction.CategoryId), "Выберите категорию");
            else
            {
                var category = await _context.Categories
                    .FirstOrDefaultAsync(c => c.Id == rec.CategoryId && (c.UserId == userId || c.UserId == null));
                if (category == null)
                    ModelState.AddModelError(nameof(RecurringTransaction.CategoryId), "Категория недоступна");
            }

            rec.ToAccountId = null;
        }

        if (rec.EndDate.HasValue && rec.EndDate < rec.StartDate)
            ModelState.AddModelError(nameof(RecurringTransaction.EndDate), "Дата окончания не может быть раньше даты начала");
    }

    private async Task PopulateLookupsAsync(string userId)
    {
        var categories = await _context.Categories
            .Where(c => c.UserId == userId || c.UserId == null)
            .OrderBy(c => c.Type).ThenBy(c => c.Name)
            .ToListAsync();

        ViewBag.Categories = categories;

        var accounts = await _context.Accounts
            .Where(a => a.UserId == userId && !a.IsClosed)
            .OrderBy(a => a.Type).ThenBy(a => a.Name)
            .ToListAsync();

        ViewBag.Accounts = accounts;
    }
}
