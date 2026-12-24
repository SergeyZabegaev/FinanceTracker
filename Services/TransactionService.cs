// TransactionService
// Отвечает за: создание, редактирование и удаление транзакций,
// проверку доступности категории, привязку/обновление тегов (TransactionTag).

using FinanceTracker.Data;
using FinanceTracker.Models;
using Microsoft.EntityFrameworkCore;

namespace FinanceTracker.Services;

public class TransactionService
{
    private readonly ApplicationDbContext _context;

    public TransactionService(ApplicationDbContext context)
    {
        _context = context;
    }

    /// <summary>
    /// Создаёт транзакцию и привязывает теги.
    /// Возвращает (success, error). Если success == false, error — текст для ModelState.
    /// </summary>
    public async Task<(bool Success, string? Error)> CreateAsync(
        string userId,
        Transaction transaction,
        int[]? tagIds)
    {
        if (transaction.Type != TransactionType.Transfer)
        {
            if (transaction.CategoryId == null)
                return (false, "Выберите категорию");

            var category = await _context.Categories
                .FirstOrDefaultAsync(c => c.Id == transaction.CategoryId
                                       && (c.UserId == userId || c.UserId == null));
            if (category == null)
                return (false, "Категория недоступна");
        }
        else
        {
            transaction.CategoryId = null;
            if (transaction.TransferDirection == TransferDirection.None)
                return (false, "Выберите направление перевода");
        }

        transaction.UserId = userId;
        _context.Add(transaction);
        await _context.SaveChangesAsync(); // чтобы получить transaction.Id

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

        return (true, null);
    }

    /// <summary>
    /// Редактирует транзакцию и обновляет её теги.
    /// Возвращает (success, error, notFound).
    /// notFound == true, если транзакция не найдена или не принадлежит пользователю.
    /// </summary>
    public async Task<(bool Success, string? Error, bool NotFound)> UpdateAsync(
        string userId,
        int id,
        Transaction transaction,
        int[]? tagIds)
    {
        if (id != transaction.Id)
            return (false, null, true);

        var existing = await _context.Transactions
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == id && t.UserId == userId);
        if (existing == null)
            return (false, null, true);

        if (transaction.Type != TransactionType.Transfer)
        {
            if (transaction.CategoryId == null)
                return (false, "Выберите категорию", false);

            var category = await _context.Categories
                .FirstOrDefaultAsync(c => c.Id == transaction.CategoryId
                                       && (c.UserId == userId || c.UserId == null));
            if (category == null)
                return (false, "Категория недоступна", false);
        }
        else
        {
            transaction.CategoryId = null;
            if (transaction.TransferDirection == TransferDirection.None)
                return (false, "Выберите направление перевода", false);
        }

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

            // Добавляем новые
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
            if (!await _context.Transactions.AnyAsync(e => e.Id == transaction.Id))
                return (false, null, true);
            throw;
        }

        return (true, null, false);
    }

    /// <summary>
    /// Удаляет транзакцию, если она принадлежит пользователю.
    /// </summary>
    public async Task DeleteAsync(string userId, int id)
    {
        var transaction = await _context.Transactions
            .FirstOrDefaultAsync(t => t.Id == id && t.UserId == userId);

        if (transaction != null)
        {
            _context.Transactions.Remove(transaction);
            await _context.SaveChangesAsync();
        }
    }

    /// <summary>
    /// Загружает транзакцию с тегами для Edit (GET). Возвращает null, если не найдена/чужая.
    /// </summary>
    public async Task<Transaction?> GetForEditAsync(string userId, int id)
    {
        return await _context.Transactions
            .Include(t => t.TransactionTags)
            .FirstOrDefaultAsync(t => t.Id == id && t.UserId == userId);
    }
}