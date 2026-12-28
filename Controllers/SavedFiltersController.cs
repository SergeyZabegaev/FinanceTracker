using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using FinanceTracker.Data;
using FinanceTracker.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FinanceTracker.Controllers;

[Authorize]
public class SavedFiltersController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public SavedFiltersController(ApplicationDbContext context,
                                  UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    // GET: SavedFilters/List — JSON-список сохранённых фильтров пользователя
    [HttpGet]
    public async Task<IActionResult> List()
    {
        var userId = _userManager.GetUserId(User);
        var filters = await _context.SavedFilters
            .Where(f => f.UserId == userId)
            .OrderBy(f => f.Name)
            .Select(f => new
            {
                id = f.Id,
                name = f.Name,
                startDate = f.StartDate,
                endDate = f.EndDate,
                typeFilter = f.TypeFilter,
                tagFilter = f.TagFilter,
                search = f.Search,
                categoryFilter = f.CategoryFilter,
                minAmount = f.MinAmount,
                maxAmount = f.MaxAmount,
                pageSize = f.PageSize
            })
            .ToListAsync();

        return Json(filters);
    }

    // POST: SavedFilters/Save — сохранить текущие параметры фильтра
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Save([FromForm] SavedFilter filter)
    {
        var userId = _userManager.GetUserId(User);

        if (string.IsNullOrWhiteSpace(filter.Name))
            return BadRequest(new { error = "Название фильтра обязательно" });

        var trimmed = filter.Name.Trim();

        // Проверка дубля названия (в памяти, как для категорий/тегов)
        var all = await _context.SavedFilters
            .Where(f => f.UserId == userId)
            .ToListAsync();

        if (all.Any(f => f.Name.Trim().ToLowerInvariant() == trimmed.ToLowerInvariant()))
            return BadRequest(new { error = "Фильтр с таким названием уже существует" });

        filter.Id = 0;
        filter.Name = trimmed;
        filter.UserId = userId;

        _context.SavedFilters.Add(filter);
        await _context.SaveChangesAsync();

        return Ok(new { id = filter.Id, name = filter.Name });
    }

    // POST: SavedFilters/Delete — удалить сохранённый фильтр
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var userId = _userManager.GetUserId(User);
        var filter = await _context.SavedFilters
            .FirstOrDefaultAsync(f => f.Id == id && f.UserId == userId);
        if (filter == null) return NotFound();

        _context.SavedFilters.Remove(filter);
        await _context.SaveChangesAsync();
        return Ok();
    }
}