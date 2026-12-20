using System.Globalization;
using System.Text;
using CsvHelper;
using CsvHelper.Configuration;
using FinanceTracker.Models;
using FinanceTracker.ViewModels;

namespace FinanceTracker.Services;

public class CsvImportService
{
    /// <summary>
    /// Декодирует байты файла: BOM (UTF-8/UTF-16), иначе пробует строгий UTF-8,
    /// при ошибке — Windows-1251.
    /// </summary>
    public string Decode(byte[] bytes)
    {
        if (bytes.Length == 0) return string.Empty;

        // BOM
        if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
            return Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3);

        if (bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE)
            return Encoding.Unicode.GetString(bytes, 2, bytes.Length - 2);

        if (bytes.Length >= 2 && bytes[0] == 0xFE && bytes[1] == 0xFF)
            return Encoding.BigEndianUnicode.GetString(bytes, 2, bytes.Length - 2);

        // Строгий UTF-8 (без BOM)
        try
        {
            var strictUtf8 = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
            return strictUtf8.GetString(bytes);
        }
        catch (DecoderFallbackException)
        {
            // Не UTF-8 — считаем Windows-1251
            return Encoding.GetEncoding(1251).GetString(bytes);
        }
    }

    /// <summary>
    /// Парсит CSV (разделитель ; или , определяется автоматически).
    /// Поддерживает кавычки, переносы строк внутри полей, разные форматы дат.
    /// </summary>
    public List<ImportRow> Parse(string content)
    {
        var rows = new List<ImportRow>();
        if (string.IsNullOrWhiteSpace(content)) return rows;

        var config = new CsvConfiguration(CultureInfo.InvariantCulture)
        {
            DetectDelimiter = true,
            HasHeaderRecord = true,
            MissingFieldFound = null,
            BadDataFound = null,
            TrimOptions = TrimOptions.Trim
        };

        using var reader = new StringReader(content);
        using var csv = new CsvReader(reader, config);

        // Пытаемся прочитать заголовок
        if (!csv.Read()) return rows;

        // Если первая строка не похожа на заголовок (первая ячейка — дата), 
        // считаем, что заголовка нет, и парсим с первой строки.
        var firstField = csv.GetField(0) ?? string.Empty;
        bool hasHeader = !TryParseDate(firstField.Trim('"'), out _);

        if (hasHeader)
        {
            csv.ReadHeader();
        }

        int dateIdx = 0, amountIdx = 1, descIdx = -1;

        if (hasHeader)
        {
            var headers = csv.HeaderRecord ?? Array.Empty<string>();
            dateIdx = FindHeader(headers, "дата", "date");
            amountIdx = FindHeader(headers, "сумма", "amount", "sum");
            descIdx = FindHeader(headers, "описание", "description", "назначение", "комментарий");

            if (dateIdx < 0) dateIdx = 0;
            if (amountIdx < 0) amountIdx = 1;
        }

        int index = 0;
        while (csv.Read())
        {
            string? dateStr = SafeGetField(csv, dateIdx);
            string? amountStr = SafeGetField(csv, amountIdx);
            string? desc = descIdx >= 0 ? SafeGetField(csv, descIdx) : null;

            if (string.IsNullOrWhiteSpace(dateStr) || string.IsNullOrWhiteSpace(amountStr))
                continue;

            if (!TryParseDate(dateStr.Trim('"'), out var date)) continue;
            if (!TryParseAmount(amountStr, out var amount)) continue;

            rows.Add(new ImportRow
            {
                Index = index++,
                Include = true,
                Date = date,
                Amount = Math.Abs(amount),
                Type = amount < 0 ? TransactionType.Expense : TransactionType.Income,
                Description = desc?.Trim('"')
            });
        }

        return rows;
    }

    private static string? SafeGetField(CsvReader csv, int index)
    {
        try { return csv.GetField(index); }
        catch (CsvHelperException) { return null; }
        catch (IndexOutOfRangeException) { return null; }
    }

    private static int FindHeader(string[] headers, params string[] names)
    {
        for (int i = 0; i < headers.Length; i++)
        {
            foreach (var n in names)
            {
                if (headers[i].Contains(n, StringComparison.OrdinalIgnoreCase))
                    return i;
            }
        }
        return -1;
    }

    private static bool TryParseDate(string s, out DateTime result)
    {
        if (string.IsNullOrWhiteSpace(s))
        {
            result = default;
            return false;
        }

        string[] formats =
        {
            "dd.MM.yyyy", "yyyy-MM-dd", "dd/MM/yyyy", "MM/dd/yyyy",
            "yyyy.MM.dd", "dd.MM.yy", "yyyy-MM-dd HH:mm:ss", "dd.MM.yyyy HH:mm"
        };

        if (DateTime.TryParseExact(s, formats, CultureInfo.InvariantCulture,
                DateTimeStyles.None, out result))
            return true;

        return DateTime.TryParse(s, CultureInfo.InvariantCulture,
            DateTimeStyles.None, out result);
    }

    private static bool TryParseAmount(string s, out decimal result)
    {
        if (string.IsNullOrWhiteSpace(s))
        {
            result = default;
            return false;
        }

        // Убираем пробелы-разделители тысяч и неразрывные пробелы, запятую → точку
        var cleaned = s
            .Replace(" ", "")
            .Replace("\u00A0", "")
            .Replace("\u202F", "")
            .Replace(",", ".")
            .Trim();

        return decimal.TryParse(cleaned, NumberStyles.Any,
            CultureInfo.InvariantCulture, out result);
    }
}