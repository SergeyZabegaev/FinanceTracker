using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using FinanceTracker.Data;
using FinanceTracker.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FinanceTracker.Controllers;

[Authorize]
public class TagsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public TagsController(ApplicationDbContext context,
                          UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    // GET: Tags/List — JSON-список тегов пользователя (для подсказок)
    [HttpGet]
    public async Task<IActionResult> List()
    {
        var userId = _userManager.GetUserId(User);
        var tags = await _context.Tags
            .Where(t => t.UserId == userId)
            .OrderBy(t => t.Name)
            .Select(t => new { id = t.Id, name = t.Name })
            .ToListAsync();
        return Json(tags);
    }

    // POST: Tags/QuickCreate — создать тег (если нет) и вернуть {id, name}
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> QuickCreate([FromForm] string name)
    {
        var userId = _userManager.GetUserId(User);

        if (string.IsNullOrWhiteSpace(name))
            return BadRequest(new { error = "Название тега обязательно" });

        var trimmed = name.Trim();
        var normalized = trimmed.ToLowerInvariant();

        var all = await _context.Tags.Where(t => t.UserId == userId).ToListAsync();
        var existing = all.FirstOrDefault(t => t.Name.Trim().ToLowerInvariant() == normalized);
        if (existing != null)
            return Ok(new { id = existing.Id, name = existing.Name });

        var tag = new Tag { Name = trimmed, UserId = userId };
        _context.Tags.Add(tag);
        await _context.SaveChangesAsync();
        return Ok(new { id = tag.Id, name = tag.Name });
    }

    // POST: Tags/Rename — переименовать тег
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Rename(int id, [FromForm] string name)
    {
        var userId = _userManager.GetUserId(User);
        if (string.IsNullOrWhiteSpace(name))
            return BadRequest(new { error = "Название тега обязательно" });

        var tag = await _context.Tags
            .FirstOrDefaultAsync(t => t.Id == id && t.UserId == userId);
        if (tag == null) return NotFound();

        var trimmed = name.Trim();
        var normalized = trimmed.ToLowerInvariant();

        var all = await _context.Tags
            .Where(t => t.UserId == userId && t.Id != id)
            .ToListAsync();

        if (all.Any(t => t.Name.Trim().ToLowerInvariant() == normalized))
            return BadRequest(new { error = "Тег с таким названием уже существует" });

        tag.Name = trimmed;
        await _context.SaveChangesAsync();
        return Ok(new { id = tag.Id, name = tag.Name });
    }

    // POST: Tags/Delete — удалить тег (каскадно снимется с транзакций)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var userId = _userManager.GetUserId(User);
        var tag = await _context.Tags
            .FirstOrDefaultAsync(t => t.Id == id && t.UserId == userId);
        if (tag == null) return NotFound();

        _context.Tags.Remove(tag);
        await _context.SaveChangesAsync();
        return Ok();
    }
}