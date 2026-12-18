using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using FinanceTracker.Data;
using FinanceTracker.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace FinanceTracker.Controllers;

[Authorize]
public class RecurringController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public RecurringController(ApplicationDbContext context,
                               UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    // GET: Recurring
    public async Task<IActionResult> Index()
    {
        var userId = _userManager.GetUserId(User);
        var items = await _context.RecurringTransactions
            .Include(r => r.Category)
            .Where(r => r.UserId == userId)
            .OrderByDescending(r => r.IsActive)
            .ThenBy(r => r.NextDate)
            .ToListAsync();

        return View(items);
    }

    // GET: Recurring/Create
    public async Task<IActionResult> Create()
    {
        await PopulateCategoriesAsync();
        return View(new RecurringTransaction
        {
            StartDate = DateTime.Today,
            NextDate = DateTime.Today,
            Recurrence = RecurrenceType.Monthly
        });
    }

    // POST: Recurring/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("Amount,Type,CategoryId,Description,Recurrence,DayOfPeriod,StartDate,EndDate,IsActive")] RecurringTransaction rec)
    {
        var userId = _userManager.GetUserId(User);

        var category = await _context.Categories
            .FirstOrDefaultAsync(c => c.Id == rec.CategoryId
                                   && (c.UserId == userId || c.UserId == null));
        if (category == null)
            ModelState.AddModelError(nameof(RecurringTransaction.CategoryId), "Категория недоступна");

        if (rec.EndDate.HasValue && rec.EndDate < rec.StartDate)
            ModelState.AddModelError(nameof(RecurringTransaction.EndDate), "Дата окончания не может быть раньше даты начала");

        if (ModelState.IsValid)
        {
            rec.UserId = userId;
            rec.NextDate = rec.StartDate;
            _context.Add(rec);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        await PopulateCategoriesAsync();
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

        await PopulateCategoriesAsync();
        return View(rec);
    }

    // POST: Recurring/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id,
        [Bind("Id,Amount,Type,CategoryId,Description,Recurrence,DayOfPeriod,StartDate,EndDate,IsActive")] RecurringTransaction rec)
    {
        if (id != rec.Id) return NotFound();

        var userId = _userManager.GetUserId(User);
        var existing = await _context.RecurringTransactions
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == id && r.UserId == userId);
        if (existing == null) return NotFound();

        var category = await _context.Categories
            .FirstOrDefaultAsync(c => c.Id == rec.CategoryId
                                   && (c.UserId == userId || c.UserId == null));
        if (category == null)
            ModelState.AddModelError(nameof(RecurringTransaction.CategoryId), "Категория недоступна");

        if (rec.EndDate.HasValue && rec.EndDate < rec.StartDate)
            ModelState.AddModelError(nameof(RecurringTransaction.EndDate), "Дата окончания не может быть раньше даты начала");

        if (ModelState.IsValid)
        {
            rec.UserId = userId;
            rec.NextDate = existing.NextDate; // сохраняем текущую следующую дату
            _context.Update(rec);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        await PopulateCategoriesAsync();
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

    private async Task PopulateCategoriesAsync()
    {
        var userId = _userManager.GetUserId(User);
        var categories = await _context.Categories
            .Where(c => c.UserId == userId || c.UserId == null)
            .OrderBy(c => c.Type).ThenBy(c => c.Name)
            .ToListAsync();

        ViewBag.Categories = categories;
    }
}
