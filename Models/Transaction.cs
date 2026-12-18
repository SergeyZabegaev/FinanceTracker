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

    // Категория необязательна: для перевода она не нужна
    [Display(Name = "Категория")]
    public int? CategoryId { get; set; }

    public Category? Category { get; set; }

    [Display(Name = "Описание")]
    public string? Description { get; set; }

    public string? UserId { get; set; }

    // Направление перевода (только для Type = Transfer)
    [Display(Name = "Направление перевода")]
    public TransferDirection TransferDirection { get; set; } = TransferDirection.None;

    public int? RecurringTransactionId { get; set; }   // Регулярные транзакции
}