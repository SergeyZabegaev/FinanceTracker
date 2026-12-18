using FinanceTracker.Data;
using FinanceTracker.Models;
using Microsoft.EntityFrameworkCore;

namespace FinanceTracker.Services;

public class RecurringTransactionsWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<RecurringTransactionsWorker> _logger;

    public RecurringTransactionsWorker(
        IServiceScopeFactory scopeFactory,
        ILogger<RecurringTransactionsWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // При старте — сразу проверяем (если приложение было выключено, а NextDate прошёл)
        await ProcessDueAsync(stoppingToken);

        // Далее — раз в сутки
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
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            var today = DateTime.Today;

            var due = await context.RecurringTransactions
                .Where(r => r.IsActive && r.NextDate <= today)
                .ToListAsync(ct);

            if (!due.Any()) return;

            foreach (var r in due)
            {
                // Создаём транзакции за все пропущенные даты (пока NextDate <= today)
                while (r.NextDate <= today && (r.EndDate == null || r.NextDate <= r.EndDate))
                {
                    var tx = new Transaction
                    {
                        Amount = r.Amount,
                        Date = r.NextDate,
                        Type = r.Type,
                        CategoryId = r.CategoryId,
                        Description = r.Description,
                        UserId = r.UserId,
                        RecurringTransactionId = r.Id
                    };

                    context.Transactions.Add(tx);

                    // Сдвигаем NextDate
                    r.NextDate = CalculateNextDate(r);
                }
            }

            await context.SaveChangesAsync(ct);
            _logger.LogInformation("Recurring transactions processed: {Count}", due.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while processing recurring transactions");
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
                return baseDate.AddDays(7);

            case RecurrenceType.Monthly:
                // Если DayOfPeriod задан — ставим его в следующем месяце (с учётом конца месяца)
                var nextMonth = new DateTime(baseDate.Year, baseDate.Month, 1).AddMonths(1);
                int day = r.DayOfPeriod ?? baseDate.Day;
                int daysInMonth = DateTime.DaysInMonth(nextMonth.Year, nextMonth.Month);
                return new DateTime(nextMonth.Year, nextMonth.Month, Math.Min(day, daysInMonth));

            case RecurrenceType.Yearly:
                var nextYear = baseDate.AddYears(1);
                // Учитываем 29 февраля
                int dayY = r.DayOfPeriod ?? baseDate.Day;
                int daysInMonthY = DateTime.DaysInMonth(nextYear.Year, baseDate.Month);
                return new DateTime(nextYear.Year, baseDate.Month, Math.Min(dayY, daysInMonthY));

            default:
                return baseDate.AddMonths(1);
        }
    }
}