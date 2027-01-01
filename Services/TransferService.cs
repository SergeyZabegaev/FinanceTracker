// TransferService
// Быстрый перевод между «Основным» и «Сберегательным» счетами.
// direction: "ToSavings" / "FromSavings" (строкой, как приходит из модалки).

using FinanceTracker.Data;
using FinanceTracker.Models;
using Microsoft.EntityFrameworkCore;

namespace FinanceTracker.Services;

public class TransferService
{
    private readonly ApplicationDbContext _context;
    private readonly AccountService _accountService;

    public TransferService(ApplicationDbContext context, AccountService accountService)
    {
        _context = context;
        _accountService = accountService;
    }

    public async Task<(bool Success, string? Error)> QuickTransferAsync(
        string userId, decimal amount, string direction)
    {
        if (amount <= 0) return (false, "Сумма должна быть больше нуля.");

        if (direction != "ToSavings" && direction != "FromSavings")
            return (false, "Не выбрано направление перевода.");

        await _accountService.EnsureDefaultAccountsAsync(userId);
        var main = await _accountService.GetDefaultAccountAsync(userId);
        var savings = await _accountService.GetSavingsAccountAsync(userId);

        if (main == null || savings == null)
            return (false, "Не найдены счета для перевода.");

        if (direction == "FromSavings")
        {
            var savingsBalance = await _accountService.GetBalanceAsync(savings.Id);
            if (savingsBalance < amount)
                return (false, $"Недостаточно средств на сберегательном счёте. Доступно: {savingsBalance:C}");
        }

        var transaction = new Transaction
        {
            Amount = amount,
            Date = DateTime.Today,
            Type = TransactionType.Transfer,
            AccountId = direction == "ToSavings" ? main.Id : savings.Id,
            ToAccountId = direction == "ToSavings" ? savings.Id : main.Id,
            CategoryId = null,
            Description = direction == "ToSavings" ? "Пополнение сбережений" : "Снятие со сбережений",
            UserId = userId
        };

        _context.Transactions.Add(transaction);
        await _context.SaveChangesAsync();

        return (true, null);
    }
}