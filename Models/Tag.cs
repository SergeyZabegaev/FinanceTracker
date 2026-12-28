using System.ComponentModel.DataAnnotations;

namespace FinanceTracker.Models;

public class Tag
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Название тега обязательно")]
    [Display(Name = "Название тега")]
    [MaxLength(50)]
    public string Name { get; set; } = string.Empty;

    public string? UserId { get; set; }
}