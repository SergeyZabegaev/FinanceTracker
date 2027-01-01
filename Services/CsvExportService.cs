// CsvExportService
// Формирует CSV: дата, тип, счёт, счёт-получатель, категория, описание, теги, сумма.
// Для Transfer — счёт-источник и счёт-получатель (Account/ToAccount).
// BOM для Excel, экранирование ; и переводов строк.

using System.Globalization;
using System.Text;
using FinanceTracker.Models;

namespace FinanceTracker.Services;

public class CsvExportService
{
    public byte[] BuildCsv(IEnumerable<Transaction> transactions)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Дата;Тип;Счёт;Счёт-получатель;Категория;Описание;Теги;Сумма");

        foreach (var t in transactions)
        {
            string type = t.Type switch
            {
                TransactionType.Income => "Доход",
                TransactionType.Expense => "Расход",
                TransactionType.Transfer => "Перевод",
                _ => "?"
            };

            var account = t.Account?.Name ?? "";
            var toAccount = t.Type == TransactionType.Transfer ? (t.ToAccount?.Name ?? "") : "";
            var category = t.Category?.Name ?? "";

            var description = (t.Description ?? string.Empty)
                .Replace(";", ",")
                .Replace("\r", " ")
                .Replace("\n", " ");

            var tags = string.Join(", ", t.TransactionTags
                .Select(tt => tt.Tag?.Name)
                .Where(n => !string.IsNullOrEmpty(n)));

            var amount = t.Amount.ToString("0.00", CultureInfo.InvariantCulture);

            sb.AppendLine($"{t.Date:yyyy-MM-dd};{type};{account};{toAccount};{category};{description};{tags};{amount}");
        }

        var preamble = Encoding.UTF8.GetPreamble();
        var body = Encoding.UTF8.GetBytes(sb.ToString());
        return preamble.Concat(body).ToArray();
    }
}