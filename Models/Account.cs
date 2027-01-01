using System.ComponentModel.DataAnnotations;

namespace FinanceTracker.Models;

public enum AccountType
{
    Cash,       // Наличные
    DebitCard,  // Карта / основной счёт
    Savings,    // Вклад / сберегательный
    Credit      // Кредит (не учитывается в «Текущем балансе»)
}

public class Account
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Название счёта обязательно")]
    [Display(Name = "Название счёта")]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Тип счёта обязателен")]
    [Display(Name = "Тип счёта")]
    public AccountType Type { get; set; } = AccountType.DebitCard;

    [Display(Name = "Начальный остаток")]
    public decimal InitialBalance { get; set; } = 0m;

    [Display(Name = "Валюта")]
    [MaxLength(10)]
    public string Currency { get; set; } = "RUB";

    [Display(Name = "Закрыт")]
    public bool IsClosed { get; set; } = false;

    public string? UserId { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}