// TransactionService
// Отвечает за: создание, редактирование и удаление транзакций,
// проверку доступности счёта/счёта-получателя/категории, привязку/обновление тегов.
// Без TransferDirection — используются AccountId / ToAccountId.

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
    /// Возвращает (success, error).
    /// </summary>
    public async Task<(bool Success, string? Error)> CreateAsync(
        string userId,
        Transaction transaction,
        int[]? tagIds)
    {
        // Проверка счёта
        var account = await _context.Accounts
            .FirstOrDefaultAsync(a => a.Id == transaction.AccountId && a.UserId == userId && !a.IsClosed);
        if (account == null)
            return (false, "Счёт недоступен");

        if (transaction.Type == TransactionType.Transfer)
        {
            if (!transaction.ToAccountId.HasValue)
                return (false, "Выберите счёт-получатель");

            if (transaction.ToAccountId == transaction.AccountId)
                return (false, "Счёт-источник и счёт-получатель не должны совпадать");

            var toAccount = await _context.Accounts
                .FirstOrDefaultAsync(a => a.Id == transaction.ToAccountId.Value && a.UserId == userId && !a.IsClosed);
            if (toAccount == null)
                return (false, "Счёт-получатель недоступен");

            transaction.CategoryId = null;
        }
        else
        {
            if (transaction.CategoryId == null)
                return (false, "Выберите категорию");

            var category = await _context.Categories
                .FirstOrDefaultAsync(c => c.Id == transaction.CategoryId && (c.UserId == userId || c.UserId == null));
            if (category == null)
                return (false, "Категория недоступна");

            transaction.ToAccountId = null;
        }

        transaction.UserId = userId;
        _context.Add(transaction);
        await _context.SaveChangesAsync();

        if (tagIds != null && tagIds.Any())
        {
            var distinct = tagIds.Distinct().ToList();
            var allowed = await _context.Tags
                .Where(t => t.UserId == userId && distinct.Contains(t.Id))
                .Select(t => t.Id)
                .ToListAsync();

            foreach (var tagId in allowed)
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

        // Проверка счёта
        var account = await _context.Accounts
            .FirstOrDefaultAsync(a => a.Id == transaction.AccountId && a.UserId == userId && !a.IsClosed);
        if (account == null)
            return (false, "Счёт недоступен", false);

        if (transaction.Type == TransactionType.Transfer)
        {
            if (!transaction.ToAccountId.HasValue)
                return (false, "Выберите счёт-получатель", false);

            if (transaction.ToAccountId == transaction.AccountId)
                return (false, "Счёт-источник и счёт-получатель не должны совпадать", false);

            var toAccount = await _context.Accounts
                .FirstOrDefaultAsync(a => a.Id == transaction.ToAccountId.Value && a.UserId == userId && !a.IsClosed);
            if (toAccount == null)
                return (false, "Счёт-получатель недоступен", false);

            transaction.CategoryId = null;
        }
        else
        {
            if (transaction.CategoryId == null)
                return (false, "Выберите категорию", false);

            var category = await _context.Categories
                .FirstOrDefaultAsync(c => c.Id == transaction.CategoryId && (c.UserId == userId || c.UserId == null));
            if (category == null)
                return (false, "Категория недоступна", false);

            transaction.ToAccountId = null;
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
                var distinct = tagIds.Distinct().ToList();
                var allowed = await _context.Tags
                    .Where(t => t.UserId == userId && distinct.Contains(t.Id))
                    .Select(t => t.Id)
                    .ToListAsync();

                foreach (var tagId in allowed)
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