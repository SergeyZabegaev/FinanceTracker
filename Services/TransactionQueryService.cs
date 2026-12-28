// TransactionQueryService
// Отвечает за: фильтрацию транзакций (даты, тип, тег, поиск по описанию,
// категория, диапазон суммы), расчёт итогов за период (доходы, расходы,
// переводы в/из сбережений), пагинацию и формирование TransactionsIndexViewModel
// для страницы Transactions/Index и для экспорта CSV.

using FinanceTracker.Data;
using FinanceTracker.Models;
using FinanceTracker.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace FinanceTracker.Services;

public class TransactionQueryService
{
    private readonly ApplicationDbContext _context;

    public TransactionQueryService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<TransactionsIndexViewModel> GetIndexAsync(
        string userId,
        DateTime? startDate,
        DateTime? endDate,
        string? typeFilter,
        int? tagFilter,
        string? search,
        int? categoryFilter,
        decimal? minAmount,
        decimal? maxAmount,
        int page,
        int pageSize)
    {
        if (page < 1) page = 1;
        if (pageSize < 1 || pageSize > 200) pageSize = 20;

        startDate ??= new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);
        endDate ??= DateTime.Now;

        var baseQuery = BuildBaseQuery(
            userId, startDate.Value, endDate.Value,
            typeFilter, tagFilter, search, categoryFilter, minAmount, maxAmount);

        // Итоги за весь период (по baseQuery, без пагинации)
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
            SavedFilters = await _context.SavedFilters
                .Where(f => f.UserId == userId)
                .OrderBy(f => f.Name)
                .ToListAsync(),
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
            TotalTransfersToSavings = totalToSavings,
            TotalTransfersFromSavings = totalFromSavings,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount
        };

        return viewModel;
    }

    /// <summary>
    /// Возвращает отфильтрованный IQueryable транзакций пользователя.
    /// Используется и в Index, и в ExportCsv, чтобы фильтры были одинаковыми.
    /// </summary>
    public IQueryable<Transaction> BuildBaseQuery(
        string userId,
        DateTime startDate,
        DateTime endDate,
        string? typeFilter,
        int? tagFilter,
        string? search,
        int? categoryFilter,
        decimal? minAmount,
        decimal? maxAmount)
    {
        var query = _context.Transactions
            .Include(t => t.Category)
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

        if (categoryFilter.HasValue)
        {
            query = query.Where(t => t.CategoryId == categoryFilter.Value);
        }

        if (minAmount.HasValue)
        {
            query = query.Where(t => t.Amount >= minAmount.Value);
        }

        if (maxAmount.HasValue)
        {
            query = query.Where(t => t.Amount <= maxAmount.Value);
        }

        // Поиск по описанию: SQLite плохо делает LIKE/LOWER для кириллицы,
        // поэтому загружаем Id + Description и фильтруем в памяти.
        // (Для PostgreSQL можно заменить на EF.Functions.ILike + pg_trgm.)
        if (!string.IsNullOrWhiteSpace(search))
        {
            // Разбиваем на слова (по пробелам), убираем пустые
            var words = search
                .Trim()
                .ToLowerInvariant()
                .Split(' ', StringSplitOptions.RemoveEmptyEntries);

            if (words.Length > 0)
            {
                var descData = query
                    .Select(t => new { t.Id, t.Description })
                    .ToList();

                var matchingIds = descData
                    .Where(x =>
                    {
                        var desc = (x.Description ?? string.Empty).ToLowerInvariant();
                        return words.Any(w => desc.Contains(w));   // хотя бы одно слово
                    })
                    .Select(x => x.Id)
                    .ToList();

                query = query.Where(t => matchingIds.Contains(t.Id));
            }
        }

        return query;
    }
}