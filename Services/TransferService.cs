// TransferService
// Отвечает за: быстрый перевод между основным и сберегательным счётом
// (QuickTransfer), проверку достаточности средств на сбережениях,
// создание транзакции типа Transfer.

using FinanceTracker.Data;
using FinanceTracker.Models;
using Microsoft.EntityFrameworkCore;

namespace FinanceTracker.Services;

public class TransferService
{
    private readonly ApplicationDbContext _context;

    public TransferService(ApplicationDbContext context)
    {
        _context = context;
    }

    /// <summary>
    /// Выполняет быстрый перевод. Возвращает (success, error).
    /// </summary>
    public async Task<(bool Success, string? Error)> QuickTransferAsync(
        string userId,
        decimal amount,
        TransferDirection direction)
    {
        if (amount <= 0)
            return (false, "Сумма должна быть больше нуля.");

        if (direction == TransferDirection.None)
            return (false, "Не выбрано направление перевода.");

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
                return (false,
                    $"Недостаточно средств на сберегательном счёте. Доступно: {currentSavings:C}");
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

        return (true, null);
    }
}