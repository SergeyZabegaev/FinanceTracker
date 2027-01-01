using FinanceTracker.Data;
using FinanceTracker.Models;
using Microsoft.EntityFrameworkCore;

namespace FinanceTracker.Services;

public class RecurringTransactionsWorker : BackgroundService
{
    private const int MaxCatchUpPerRun = 100;

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<RecurringTransactionsWorker> _logger;
    private static readonly SemaphoreSlim _gate = new(1, 1);

    public RecurringTransactionsWorker(
        IServiceScopeFactory scopeFactory,
        ILogger<RecurringTransactionsWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await ProcessDueAsync(stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(TimeSpan.FromHours(24), stoppingToken);
            }
            catch (TaskCanceledException)
            {
                break;
            }

            await ProcessDueAsync(stoppingToken);
        }
    }

    private async Task ProcessDueAsync(CancellationToken ct)
    {
        if (!await _gate.WaitAsync(0, ct))
        {
            _logger.LogInformation("RecurringTransactionsWorker: previous run still in progress, skipping");
            return;
        }

        try
        {
            using var scope = _scopeFactory.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            var today = DateTime.Today;

            var due = await context.RecurringTransactions
                .Where(r => r.IsActive && r.NextDate <= today)
                .ToListAsync(ct);

            if (!due.Any()) return;

            int totalCreated = 0;

            foreach (var r in due)
            {
                int created = 0;

                while (r.NextDate <= today
                       && (r.EndDate == null || r.NextDate <= r.EndDate)
                       && created < MaxCatchUpPerRun)
                {
                    var tx = new Transaction
                    {
                        Amount = r.Amount,
                        Date = r.NextDate,
                        Type = r.Type,
                        CategoryId = r.CategoryId,
                        Description = r.Description,
                        UserId = r.UserId,
                        AccountId = r.AccountId,
                        ToAccountId = r.ToAccountId,
                        RecurringTransactionId = r.Id
                    };

                    context.Transactions.Add(tx);
                    r.NextDate = CalculateNextDate(r);
                    created++;
                }

                if (created == MaxCatchUpPerRun)
                {
                    _logger.LogWarning(
                        "RecurringTransaction {Id}: reached catch-up limit ({Limit}) for this run; remaining will be processed next time",
                        r.Id, MaxCatchUpPerRun);
                }

                totalCreated += created;
            }

            await context.SaveChangesAsync(ct);
            _logger.LogInformation("Recurring transactions processed: {Templates}, created: {Created}",
                due.Count, totalCreated);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while processing recurring transactions");
        }
        finally
        {
            _gate.Release();
        }
    }

    private static DateTime CalculateNextDate(RecurringTransaction r)
    {
        var baseDate = r.NextDate;

        switch (r.Recurrence)
        {
            case RecurrenceType.Daily:
                return baseDate.AddDays(1);

            case RecurrenceType.Weekly:
                if (r.DayOfPeriod.HasValue && r.DayOfPeriod.Value >= 0 && r.DayOfPeriod.Value <= 6)
                {
                    var targetDay = (DayOfWeek)r.DayOfPeriod.Value;
                    var daysAhead = ((int)targetDay - (int)baseDate.DayOfWeek + 7) % 7;
                    if (daysAhead == 0) daysAhead = 7;
                    return baseDate.AddDays(daysAhead);
                }
                return baseDate.AddDays(7);

            case RecurrenceType.Monthly:
                var nextMonth = new DateTime(baseDate.Year, baseDate.Month, 1).AddMonths(1);
                int day = r.DayOfPeriod ?? r.StartDate.Day;
                int daysInMonth = DateTime.DaysInMonth(nextMonth.Year, nextMonth.Month);
                return new DateTime(nextMonth.Year, nextMonth.Month, Math.Min(day, daysInMonth));

            case RecurrenceType.Yearly:
                var nextYear = baseDate.AddYears(1);
                int dayY = r.DayOfPeriod ?? r.StartDate.Day;
                int monthY = r.StartDate.Month;
                int daysInMonthY = DateTime.DaysInMonth(nextYear.Year, monthY);
                return new DateTime(nextYear.Year, monthY, Math.Min(dayY, daysInMonthY));

            default:
                return baseDate.AddMonths(1);
        }
    }
}