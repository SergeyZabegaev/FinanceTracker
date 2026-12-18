using System.Globalization;
using System.Text;
using FinanceTracker.Models;
using FinanceTracker.ViewModels;

namespace FinanceTracker.Services;

public class CsvImportService
{
    // Парсит CSV-файл в список ImportRow.
    // Поддерживает разделители ';' и ',', форматы дат dd.MM.yyyy / yyyy-MM-dd / dd/MM/yyyy,
    // знак суммы (- = расход, + = доход).
    public List<ImportRow> Parse(string content)
    {
        var rows = new List<ImportRow>();
        var lines = content
            .Replace("\r\n", "\n")
            .Replace("\r", "\n")
            .Split('\n', StringSplitOptions.RemoveEmptyEntries);

        if (lines.Length == 0) return rows;

        // Определяем разделитель по первой строке
        var delimiter = lines[0].Contains(';') ? ';' : ',';

        // Ищем строку заголовков (если первая строка — не дата, считаем её заголовком)
        int startIndex = 0;
        if (!LooksLikeDate(lines[0].Split(delimiter)[0]))
        {
            startIndex = 1; // пропускаем заголовок
        }

        int index = 0;
        for (int i = startIndex; i < lines.Length; i++)
        {
            var parts = lines[i].Split(delimiter);
            if (parts.Length < 2) continue;

            // Пытаемся найти дату, сумму, описание
            // Предполагаем порядок: дата;сумма;описание (или дата;описание;сумма)
            DateTime? date = null;
            decimal? amount = null;
            string? description = null;

            foreach (var part in parts)
            {
                var trimmed = part.Trim().Trim('"');
                if (date == null && TryParseDate(trimmed, out var d)) { date = d; continue; }
                if (amount == null && TryParseAmount(trimmed, out var a)) { amount = a; continue; }
                if (!string.IsNullOrWhiteSpace(trimmed) && description == null) description = trimmed;
            }

            if (date == null || amount == null) continue;

            // Тип: по знаку суммы (отрицательная = расход, положительная = доход)
            var type = amount.Value < 0 ? TransactionType.Expense : TransactionType.Income;
            var absAmount = Math.Abs(amount.Value);

            rows.Add(new ImportRow
            {
                Index = index++,
                Include = true,
                Date = date.Value,
                Amount = absAmount,
                Type = type,
                Description = description
            });
        }

        return rows;
    }

    private static bool LooksLikeDate(string s) => TryParseDate(s.Trim().Trim('"'), out _);

    private static bool TryParseDate(string s, out DateTime result)
    {
        string[] formats = { "dd.MM.yyyy", "yyyy-MM-dd", "dd/MM/yyyy", "MM/dd/yyyy", "yyyy.MM.dd" };
        return DateTime.TryParseExact(s, formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out result)
            || DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.None, out result);
    }

    private static bool TryParseAmount(string s, out decimal result)
    {
        // Убираем пробелы (разделители тысяч), заменяем запятую на точку
        var cleaned = s.Replace(" ", "").Replace("\u00A0", "").Replace(",", ".");
        return decimal.TryParse(cleaned, NumberStyles.Any, CultureInfo.InvariantCulture, out result);
    }
}