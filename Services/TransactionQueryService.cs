// TransactionQueryService
// Фильтрация/итоги/пагинация/ViewModel. Сбережения и текущий баланс — через AccountService.

using FinanceTracker.Data;
using FinanceTracker.Models;
using FinanceTracker.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace FinanceTracker.Services;

public class TransactionQueryService
{
    private readonly ApplicationDbContext _context;
    private readonly AccountService _accountService;

    public TransactionQueryService(ApplicationDbContext context, AccountService accountService)
    {
        _context = context;
        _accountService = accountService;
    }

    public async Task<TransactionsIndexViewModel> GetIndexAsync(
        string userId,
        DateTime? startDate, DateTime? endDate,
        string? typeFilter, int? tagFilter, string? search,
        int? categoryFilter, decimal? minAmount, decimal? maxAmount,
        int page, int pageSize)
    {
        if (page < 1) page = 1;
        if (pageSize < 1 || pageSize > 200) pageSize = 20;

        startDate ??= new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);
        endDate ??= DateTime.Now;

        var baseQuery = BuildBaseQuery(userId, startDate.Value, endDate.Value,
            typeFilter, tagFilter, search, categoryFilter, minAmount, maxAmount);

        var rawData = await baseQuery
            .Select(t => new { t.Type, t.Amount })
            .ToListAsync();

        var totalIncome = rawData.Where(x => x.Type == TransactionType.Income).Sum(x => x.Amount);
        var totalExpense = rawData.Where(x => x.Type == TransactionType.Expense).Sum(x => x.Amount);

        var totalCount = await baseQuery.CountAsync();

        var transactions = await baseQuery
            .Include(t => t.TransactionTags).ThenInclude(tt => tt.Tag)
            .OrderByDescending(t => t.Date).ThenByDescending(t => t.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .ToListAsync();

        var vm = new TransactionsIndexViewModel
        {
            Transactions = transactions,
            Categories = await _context.Categories.Where(c => c.UserId == userId || c.UserId == null).ToListAsync(),
            Tags = await _context.Tags.Where(t => t.UserId == userId).OrderBy(t => t.Name).ToListAsync(),
            SavedFilters = await _context.SavedFilters.Where(f => f.UserId == userId).OrderBy(f => f.Name).ToListAsync(),
            TagFilter = tagFilter,
            Search = search,
            CategoryFilter = categoryFilter,
            MinAmount = minAmount,
            MaxAmount = maxAmount,
            StartDate = startDate.Value,
            EndDate = endDate.Value,
            TypeFilter = typeFilter,
            TotalIncome = totalIncome,
            TotalExpense = totalExpense,
            CurrentBalance = await _accountService.GetCurrentBalanceAsync(userId),
            TotalSavings = await _accountService.GetSavingsTotalAsync(userId),
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount
        };

        return vm;
    }

    public IQueryable<Transaction> BuildBaseQuery(
        string userId, DateTime startDate, DateTime endDate,
        string? typeFilter, int? tagFilter, string? search,
        int? categoryFilter, decimal? minAmount, decimal? maxAmount)
    {
        var query = _context.Transactions
            .Include(t => t.Category)
            .Where(t => t.UserId == userId)
            .Where(t => t.Date >= startDate && t.Date <= endDate);

        if (!string.IsNullOrEmpty(typeFilter) && Enum.TryParse<TransactionType>(typeFilter, out var parsedType))
            query = query.Where(t => t.Type == parsedType);

        if (tagFilter.HasValue)
            query = query.Where(t => t.TransactionTags.Any(tt => tt.TagId == tagFilter.Value));

        if (categoryFilter.HasValue)
            query = query.Where(t => t.CategoryId == categoryFilter.Value);

        if (minAmount.HasValue)
            query = query.Where(t => t.Amount >= minAmount.Value);

        if (maxAmount.HasValue)
            query = query.Where(t => t.Amount <= maxAmount.Value);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var words = search.Trim().ToLowerInvariant()
                .Split(' ', StringSplitOptions.RemoveEmptyEntries);

            if (words.Length > 0)
            {
                var descData = query.Select(t => new { t.Id, t.Description }).ToList();
                var matchingIds = descData
                    .Where(x => words.Any(w => (x.Description ?? "").ToLowerInvariant().Contains(w)))
                    .Select(x => x.Id).ToList();
                query = query.Where(t => matchingIds.Contains(t.Id));
            }
        }

        return query;
    }
}