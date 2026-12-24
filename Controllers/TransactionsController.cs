using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using FinanceTracker.ViewModels;
using FinanceTracker.Data;
using FinanceTracker.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text;

namespace FinanceTracker.Controllers;

[Authorize]
public class TransactionsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public TransactionsController(ApplicationDbContext context,
                                  UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    // GET: Transactions
    public async Task<IActionResult> Index(
        DateTime? startDate,
        DateTime? endDate,
        string? typeFilter,
        int? tagFilter,
        int page = 1,
        int pageSize = 20)
    {
        if (page < 1) page = 1;
        if (pageSize < 1 || pageSize > 200) pageSize = 20;

        startDate ??= new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);
        endDate ??= DateTime.Now;

        var userId = _userManager.GetUserId(User);

        var baseQuery = _context.Transactions
            .Include(t => t.Category)
            .Where(t => t.UserId == userId)
            .Where(t => t.Date >= startDate && t.Date <= endDate);

        if (!string.IsNullOrEmpty(typeFilter) &&
            Enum.TryParse<TransactionType>(typeFilter, out var parsedType))
        {
            baseQuery = baseQuery.Where(t => t.Type == parsedType);
        }

        if (tagFilter.HasValue)
        {
            baseQuery = baseQuery.Where(t => t.TransactionTags.Any(tt => tt.TagId == tagFilter.Value));
        }

        var rawData = await baseQuery
            .Select(t => new { t.Type, t.Amount, t.TransferDirection })
            .ToListAsync();

        var totalIncome = rawData
            .Where(x => x.Type == TransactionType.Income)
            .Sum(x => x.Amount);

        var totalExpense = rawData
            .Where(x => x.Type == TransactionType.Expense)
            .Sum(x => x.Amount);

        var totalToSavings = rawData
            .Where(x => x.Type == TransactionType.Transfer
                     && x.TransferDirection == TransferDirection.ToSavings)
            .Sum(x => x.Amount);

        var totalFromSavings = rawData
            .Where(x => x.Type == TransactionType.Transfer
                     && x.TransferDirection == TransferDirection.FromSavings)
            .Sum(x => x.Amount);

        var totalCount = await baseQuery.CountAsync();

        var transactions = await baseQuery
            .Include(t => t.TransactionTags)
            .ThenInclude(tt => tt.Tag)
            .OrderByDescending(t => t.Date)
            .ThenByDescending(t => t.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        var viewModel = new TransactionsIndexViewModel
        {
            Transactions = transactions,
            Categories = await _context.Categories
                .Where(c => c.UserId == userId || c.UserId == null)
                .ToListAsync(),
            Tags = await _context.Tags
                .Where(t => t.UserId == userId)
                .OrderBy(t => t.Name)
                .ToListAsync(),
            TagFilter = tagFilter,
            StartDate = startDate.Value,
            EndDate = endDate.Value,
            TypeFilter = typeFilter,
            TotalIncome = totalIncome,
            TotalExpense = totalExpense,
            TotalTransfersToSavings = totalToSavings,
            TotalTransfersFromSavings = totalFromSavings,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount
        };

        return View(viewModel);
    }

    // GET: Transactions/Create
    public async Task<IActionResult> Create()
    {
        var userId = _userManager.GetUserId(User);

        ViewBag.Categories = await _context.Categories
            .Where(c => c.UserId == userId || c.UserId == null)
            .ToListAsync();

        ViewBag.Tags = await _context.Tags
            .Where(t => t.UserId == userId)
            .OrderBy(t => t.Name)
            .ToListAsync();

        return View();
    }

    // POST: Transactions/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("Amount,Date,Type,CategoryId,Description,TransferDirection")] Transaction transaction,
        int[]? tagIds)
    {
        var userId = _userManager.GetUserId(User);

        if (transaction.Type != TransactionType.Transfer)
        {
            if (transaction.CategoryId == null)
            {
                ModelState.AddModelError(nameof(Transaction.CategoryId), "Выберите категорию");
            }
            else
            {
                var category = await _context.Categories
                    .FirstOrDefaultAsync(c => c.Id == transaction.CategoryId
                                           && (c.UserId == userId || c.UserId == null));
                if (category == null)
                    ModelState.AddModelError(nameof(Transaction.CategoryId), "Категория недоступна");
            }
        }
        else
        {
            transaction.CategoryId = null;
            if (transaction.TransferDirection == TransferDirection.None)
                ModelState.AddModelError(nameof(Transaction.TransferDirection), "Выберите направление перевода");
        }

        if (ModelState.IsValid)
        {
            transaction.UserId = userId;
            _context.Add(transaction);
            await _context.SaveChangesAsync();  // чтобы получить transaction.Id

            if (tagIds != null && tagIds.Any())
            {
                var distinctTagIds = tagIds.Distinct().ToList();
                var allowedTagIds = await _context.Tags
                    .Where(t => t.UserId == userId && distinctTagIds.Contains(t.Id))
                    .Select(t => t.Id)
                    .ToListAsync();

                foreach (var tagId in allowedTagIds)
                {
                    _context.TransactionTags.Add(new TransactionTag
                    {
                        TransactionId = transaction.Id,
                        TagId = tagId
                    });
                }
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Index));
        }

        ViewBag.Categories = await _context.Categories
            .Where(c => c.UserId == userId || c.UserId == null)
            .ToListAsync();

        ViewBag.Tags = await _context.Tags
            .Where(t => t.UserId == userId)
            .OrderBy(t => t.Name)
            .ToListAsync();

        return View(transaction);
    }

    // GET: Transactions/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();
        var userId = _userManager.GetUserId(User);

        var transaction = await _context.Transactions
            .Include(t => t.TransactionTags)
            .FirstOrDefaultAsync(t => t.Id == id && t.UserId == userId);
        if (transaction == null) return NotFound();

        ViewBag.Categories = await _context.Categories
            .Where(c => c.UserId == userId || c.UserId == null)
            .ToListAsync();

        ViewBag.Tags = await _context.Tags
            .Where(t => t.UserId == userId)
            .OrderBy(t => t.Name)
            .ToListAsync();

        ViewBag.SelectedTagIds = transaction.TransactionTags
            .Select(tt => tt.TagId)
            .ToList();

        return View(transaction);
    }

    // POST: Transactions/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id,
        [Bind("Id,Amount,Date,Type,CategoryId,Description,TransferDirection")] Transaction transaction,
        int[]? tagIds)
    {
        if (id != transaction.Id) return NotFound();

        var userId = _userManager.GetUserId(User);

        var existing = await _context.Transactions
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == id && t.UserId == userId);
        if (existing == null) return NotFound();

        if (transaction.Type != TransactionType.Transfer)
        {
            if (transaction.CategoryId == null)
                ModelState.AddModelError(nameof(Transaction.CategoryId), "Выберите категорию");
            else
            {
                var category = await _context.Categories
                    .FirstOrDefaultAsync(c => c.Id == transaction.CategoryId
                                           && (c.UserId == userId || c.UserId == null));
                if (category == null)
                    ModelState.AddModelError(nameof(Transaction.CategoryId), "Категория недоступна");
            }
        }
        else
        {
            transaction.CategoryId = null;
            if (transaction.TransferDirection == TransferDirection.None)
                ModelState.AddModelError(nameof(Transaction.TransferDirection), "Выберите направление перевода");
        }

        if (ModelState.IsValid)
        {
            try
            {
                transaction.UserId = userId;
                _context.Update(transaction);
                await _context.SaveChangesAsync();

                // Удаляем старые привязки тегов
                var oldLinks = await _context.TransactionTags
                    .Where(tt => tt.TransactionId == transaction.Id)
                    .ToListAsync();
                _context.TransactionTags.RemoveRange(oldLinks);

                // Добавляем новые (только принадлежащие пользователю)
                if (tagIds != null && tagIds.Any())
                {
                    var distinctTagIds = tagIds.Distinct().ToList();
                    var allowedTagIds = await _context.Tags
                        .Where(t => t.UserId == userId && distinctTagIds.Contains(t.Id))
                        .Select(t => t.Id)
                        .ToListAsync();

                    foreach (var tagId in allowedTagIds)
                    {
                        _context.TransactionTags.Add(new TransactionTag
                        {
                            TransactionId = transaction.Id,
                            TagId = tagId
                        });
                    }
                }

                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!TransactionExists(transaction.Id)) return NotFound();
                else throw;
            }
            return RedirectToAction(nameof(Index));
        }

        ViewBag.Categories = await _context.Categories
            .Where(c => c.UserId == userId || c.UserId == null)
            .ToListAsync();

        ViewBag.Tags = await _context.Tags
            .Where(t => t.UserId == userId)
            .OrderBy(t => t.Name)
            .ToListAsync();

        ViewBag.SelectedTagIds = tagIds?.ToList() ?? new List<int>();

        return View(transaction);
    }

    // POST: Transactions/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var userId = _userManager.GetUserId(User);
        var transaction = await _context.Transactions
            .FirstOrDefaultAsync(t => t.Id == id && t.UserId == userId);

        if (transaction != null)
        {
            _context.Transactions.Remove(transaction);
            await _context.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Index));
    }

    // GET: Transactions/ExportCsv
    public async Task<IActionResult> ExportCsv(
        DateTime? startDate,
        DateTime? endDate,
        string? typeFilter,
        int? tagFilter)
    {
        startDate ??= new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);
        endDate ??= DateTime.Now;

        var userId = _userManager.GetUserId(User);

        var query = _context.Transactions
            .Include(t => t.Category)
            .Include(t => t.TransactionTags)
            .ThenInclude(tt => tt.Tag)
            .Where(t => t.UserId == userId)
            .Where(t => t.Date >= startDate && t.Date <= endDate);

        if (!string.IsNullOrEmpty(typeFilter) &&
            Enum.TryParse<TransactionType>(typeFilter, out var parsedType))
        {
            query = query.Where(t => t.Type == parsedType);
        }

        if (tagFilter.HasValue)
        {
            query = query.Where(t => t.TransactionTags.Any(tt => tt.TagId == tagFilter.Value));
        }

        var transactions = await query
            .OrderByDescending(t => t.Date)
            .ThenByDescending(t => t.Id)
            .ToListAsync();

        var sb = new StringBuilder();
        sb.AppendLine("Дата;Тип;Категория;Описание;Теги;Сумма");

        foreach (var t in transactions)
        {
            string type = t.Type switch
            {
                TransactionType.Income => "Доход",
                TransactionType.Expense => "Расход",
                TransactionType.Transfer => t.TransferDirection == TransferDirection.ToSavings
                    ? "Перевод → Сбережения"
                    : "Перевод ← Со сбережений",
                _ => "?"
            };

            var category = t.Category?.Name ?? "";
            var description = (t.Description ?? string.Empty)
                .Replace(";", ",")
                .Replace("\r", " ")
                .Replace("\n", " ");

            var tags = string.Join(", ", t.TransactionTags
                .Select(tt => tt.Tag?.Name)
                .Where(n => !string.IsNullOrEmpty(n)));

            var amount = t.Amount.ToString("0.00",
                System.Globalization.CultureInfo.InvariantCulture);

            sb.AppendLine($"{t.Date:yyyy-MM-dd};{type};{category};{description};{tags};{amount}");
        }

        var preamble = Encoding.UTF8.GetPreamble();
        var body = Encoding.UTF8.GetBytes(sb.ToString());
        var bytes = preamble.Concat(body).ToArray();

        var fileName = $"transactions_{startDate:yyyyMMdd}_{endDate:yyyyMMdd}.csv";
        return File(bytes, "text/csv; charset=utf-8", fileName);
    }

    // POST: Transactions/QuickTransfer
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> QuickTransfer(decimal amount, TransferDirection direction)
    {
        if (amount <= 0)
        {
            TempData["ErrorMessage"] = "Сумма должна быть больше нуля.";
            return RedirectToAction(nameof(Index));
        }

        if (direction == TransferDirection.None)
        {
            TempData["ErrorMessage"] = "Не выбрано направление перевода.";
            return RedirectToAction(nameof(Index));
        }

        var userId = _userManager.GetUserId(User);

        if (direction == TransferDirection.FromSavings)
        {
            var rawTransfers = await _context.Transactions
                .Where(t => t.UserId == userId && t.Type == TransactionType.Transfer)
                .Select(t => new { t.Amount, t.TransferDirection })
                .ToListAsync();

            var currentSavings = rawTransfers
                .Where(x => x.TransferDirection == TransferDirection.ToSavings)
                .Sum(x => x.Amount)
                - rawTransfers
                .Where(x => x.TransferDirection == TransferDirection.FromSavings)
                .Sum(x => x.Amount);

            if (currentSavings < amount)
            {
                TempData["ErrorMessage"] =
                    $"Недостаточно средств на сберегательном счёте. Доступно: {currentSavings:C}";
                return RedirectToAction(nameof(Index));
            }
        }

        var transaction = new Transaction
        {
            Amount = amount,
            Date = DateTime.Today,
            Type = TransactionType.Transfer,
            TransferDirection = direction,
            CategoryId = null,
            Description = direction == TransferDirection.ToSavings
                ? "Пополнение сбережений"
                : "Снятие со сбережений",
            UserId = userId
        };

        _context.Transactions.Add(transaction);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = direction == TransferDirection.ToSavings
            ? $"Сбережения пополнены на {amount:C}"
            : $"Со сбережений снято {amount:C}";

        return RedirectToAction(nameof(Index));
    }

    private bool TransactionExists(int id) =>
        _context.Transactions.Any(e => e.Id == id);
}