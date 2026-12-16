using System.ComponentModel.DataAnnotations;

namespace FinanceTracker.Models;

public class SavingsGoal
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Название цели обязательно")]
    [Display(Name = "Название цели")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Целевая сумма обязательна")]
    [Range(0.01, double.MaxValue, ErrorMessage = "Целевая сумма должна быть больше нуля")]
    [Display(Name = "Целевая сумма")]
    public decimal TargetAmount { get; set; }

    [Display(Name = "Дедлайн")]
    [DataType(DataType.Date)]
    public DateTime? Deadline { get; set; }

    [Display(Name = "Описание")]
    public string? Description { get; set; }

    public string? UserId { get; set; }
}