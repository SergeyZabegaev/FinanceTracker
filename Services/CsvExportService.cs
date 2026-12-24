// CsvExportService
// Отвечает за: формирование CSV-файла (заголовки, экранирование ;
// и переводов строк, колонка «Теги», BOM для Excel) по отфильтрованным транзакциям.

using System.Globalization;
using System.Text;
using FinanceTracker.Models;

namespace FinanceTracker.Services;

public class CsvExportService
{
    /// <summary>
    /// Формирует CSV (байты с BOM) по списку транзакций (с Category и TransactionTags/Tag).
    /// </summary>
    public byte[] BuildCsv(IEnumerable<Transaction> transactions)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Дата;Тип;Категория;Описание;Теги;Сумма");

        foreach (var t in transactions)
        {
            string type = t.Type switch
            {
                TransactionType.Income => "Доход",
                TransactionType.Expense => "Расход",
                TransactionType.Transfer => t.TransferDirection == TransferDirection.ToSavings
                    ? "Перевод → Сбережения"
                    : "Перевод ← Со сбережений",
                _ => "?"
            };

            var category = t.Category?.Name ?? "";
            var description = (t.Description ?? string.Empty)
                .Replace(";", ",")
                .Replace("\r", " ")
                .Replace("\n", " ");

            var tags = string.Join(", ", t.TransactionTags
                .Select(tt => tt.Tag?.Name)
                .Where(n => !string.IsNullOrEmpty(n)));

            var amount = t.Amount.ToString("0.00", CultureInfo.InvariantCulture);

            sb.AppendLine($"{t.Date:yyyy-MM-dd};{type};{category};{description};{tags};{amount}");
        }

        var preamble = Encoding.UTF8.GetPreamble();
        var body = Encoding.UTF8.GetBytes(sb.ToString());
        return preamble.Concat(body).ToArray();
    }
}