using System.ComponentModel.DataAnnotations;

namespace FinanceTracker.Models;

public enum RecurrenceType
{
    Daily,
    Weekly,
    Monthly,
    Yearly
}

public class RecurringTransaction
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Сумма обязательна")]
    [Range(0.01, double.MaxValue, ErrorMessage = "Сумма должна быть больше нуля")]
    [Display(Name = "Сумма")]
    public decimal Amount { get; set; }

    [Required(ErrorMessage = "Тип операции обязателен")]
    [Display(Name = "Тип операции")]
    public TransactionType Type { get; set; }

    [Display(Name = "Категория")]
    public int? CategoryId { get; set; }

    public Category? Category { get; set; }

    [Display(Name = "Описание")]
    public string? Description { get; set; }

    [Required(ErrorMessage = "Счёт обязателен")]
    [Display(Name = "Счёт")]
    public int AccountId { get; set; }

    public Account? Account { get; set; }

    [Display(Name = "Счёт-получатель")]
    public int? ToAccountId { get; set; }

    public Account? ToAccount { get; set; }

    [Required]
    [Display(Name = "Периодичность")]
    public RecurrenceType Recurrence { get; set; } = RecurrenceType.Monthly;

    [Display(Name = "День месяца / день недели")]
    public int? DayOfPeriod { get; set; }

    [Required]
    [Display(Name = "Дата начала")]
    [DataType(DataType.Date)]
    public DateTime StartDate { get; set; } = DateTime.Today;

    [Display(Name = "Дата окончания")]
    [DataType(DataType.Date)]
    public DateTime? EndDate { get; set; }

    [Display(Name = "Следующая дата")]
    [DataType(DataType.Date)]
    public DateTime NextDate { get; set; } = DateTime.Today;

    [Display(Name = "Активен")]
    public bool IsActive { get; set; } = true;

    public string? UserId { get; set; }
}