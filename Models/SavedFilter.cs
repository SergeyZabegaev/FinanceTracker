using System.ComponentModel.DataAnnotations;

namespace FinanceTracker.Models;

public class SavedFilter
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Название фильтра обязательно")]
    [Display(Name = "Название")]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    public string? UserId { get; set; }

    // Параметры фильтра (все опциональны)
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public string? TypeFilter { get; set; }
    public int? TagFilter { get; set; }
    public string? Search { get; set; }
    public int? CategoryFilter { get; set; }
    public decimal? MinAmount { get; set; }
    public decimal? MaxAmount { get; set; }
    public int? PageSize { get; set; }
}