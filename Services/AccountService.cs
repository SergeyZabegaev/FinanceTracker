// AccountService
// Список счетов, баланс счёта, «Текущий баланс» (не закрытые, без Credit),
// «Сбережения» (Savings), создание «Основного» и «Сберегательного» по умолчанию.

using FinanceTracker.Data;
using FinanceTracker.Models;
using Microsoft.EntityFrameworkCore;

namespace FinanceTracker.Services;

public class AccountService
{
    private readonly ApplicationDbContext _context;

    public AccountService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<Account>> GetUserAccountsAsync(string userId)
    {
        return await _context.Accounts
            .Where(a => a.UserId == userId)
            .OrderBy(a => a.Type).ThenBy(a => a.Name)
            .ToListAsync();
    }

    public async Task<decimal> GetBalanceAsync(int accountId)
    {
        var account = await _context.Accounts.FirstOrDefaultAsync(a => a.Id == accountId);
        if (account == null) return 0m;

        var raw = await _context.Transactions
            .Where(t => t.AccountId == accountId || t.ToAccountId == accountId)
            .Select(t => new { t.Type, t.Amount, t.AccountId, t.ToAccountId })
            .ToListAsync();

        decimal balance = account.InitialBalance;

        foreach (var t in raw)
        {
            if (t.Type == TransactionType.Income && t.AccountId == accountId)
                balance += t.Amount;
            else if (t.Type == TransactionType.Expense && t.AccountId == accountId)
                balance -= t.Amount;
            else if (t.Type == TransactionType.Transfer)
            {
                if (t.AccountId == accountId) balance -= t.Amount;
                if (t.ToAccountId == accountId) balance += t.Amount;
            }
        }

        return balance;
    }

    public async Task<decimal> GetCurrentBalanceAsync(string userId)
    {
        var accounts = await _context.Accounts
            .Where(a => a.UserId == userId
                        && !a.IsClosed
                        && a.Type != AccountType.Credit
                        && a.Type != AccountType.Savings)   // <-- исключаем сбережения
            .ToListAsync();

        decimal total = 0m;
        foreach (var acc in accounts)
            total += await GetBalanceAsync(acc.Id);

        return total;
    }

    public async Task<decimal> GetSavingsTotalAsync(string userId)
    {
        var accounts = await _context.Accounts
            .Where(a => a.UserId == userId && a.Type == AccountType.Savings)
            .ToListAsync();

        decimal total = 0m;
        foreach (var acc in accounts)
            total += await GetBalanceAsync(acc.Id);

        return total;
    }

    public async Task EnsureDefaultAccountsAsync(string userId)
    {
        var accounts = await _context.Accounts.Where(a => a.UserId == userId).ToListAsync();

        if (!accounts.Any(a => a.Type == AccountType.DebitCard))
        {
            _context.Accounts.Add(new Account
            {
                Name = "Основной",
                Type = AccountType.DebitCard,
                InitialBalance = 0m,
                Currency = "RUB",
                UserId = userId
            });
        }

        if (!accounts.Any(a => a.Type == AccountType.Savings))
        {
            _context.Accounts.Add(new Account
            {
                Name = "Сберегательный",
                Type = AccountType.Savings,
                InitialBalance = 0m,
                Currency = "RUB",
                UserId = userId
            });
        }

        await _context.SaveChangesAsync();
    }

    public async Task<Account?> GetDefaultAccountAsync(string userId)
    {
        return await _context.Accounts
            .Where(a => a.UserId == userId && a.Type == AccountType.DebitCard)
            .OrderBy(a => a.Id)
            .FirstOrDefaultAsync();
    }

    public async Task<Account?> GetSavingsAccountAsync(string userId)
    {
        return await _context.Accounts
            .Where(a => a.UserId == userId && a.Type == AccountType.Savings)
            .OrderBy(a => a.Id)
            .FirstOrDefaultAsync();
    }
}