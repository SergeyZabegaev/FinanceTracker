using System.ComponentModel.DataAnnotations;

namespace FinanceTracker.Models;

public class Transaction
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Сумма обязательна")]
    [Range(0.01, double.MaxValue, ErrorMessage = "Сумма должна быть больше нуля")]
    [Display(Name = "Сумма")]
    public decimal Amount { get; set; }

    [Required(ErrorMessage = "Дата обязательна")]
    [Display(Name = "Дата")]
    [DataType(DataType.Date)]
    public DateTime Date { get; set; } = DateTime.Today;

    [Required(ErrorMessage = "Тип операции обязателен")]
    [Display(Name = "Тип операции")]
    public TransactionType Type { get; set; }

    [Display(Name = "Категория")]
    public int? CategoryId { get; set; }

    public Category? Category { get; set; }

    [Display(Name = "Описание")]
    public string? Description { get; set; }

    public string? UserId { get; set; }

    // Счёт (для Income/Expense — счёт операции; для Transfer — счёт-источник)
    [Required(ErrorMessage = "Счёт обязателен")]
    [Display(Name = "Счёт")]
    public int AccountId { get; set; }

    public Account? Account { get; set; }

    // Счёт-получатель (только для Transfer)
    [Display(Name = "Счёт-получатель")]
    public int? ToAccountId { get; set; }

    public Account? ToAccount { get; set; }

    public int? RecurringTransactionId { get; set; }

    public Guid? ImportBatchId { get; set; }
    public string? ImportRowHash { get; set; }

    public List<TransactionTag> TransactionTags { get; set; } = new();
}