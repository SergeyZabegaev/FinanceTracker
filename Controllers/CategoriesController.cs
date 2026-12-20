using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using FinanceTracker.Data;
using FinanceTracker.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FinanceTracker.Controllers;

[Authorize]
public class CategoriesController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public CategoriesController(ApplicationDbContext context,
                                UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    // GET: Categories
    public async Task<IActionResult> Index()
    {
        var userId = _userManager.GetUserId(User);
        var categories = await _context.Categories
            .Where(c => c.IsSystem || c.UserId == userId)
            .OrderBy(c => c.Type)
            .ThenBy(c => c.Name)
            .ToListAsync();
        return View(categories);
    }

    // GET: Categories/Create
    public IActionResult Create() => View();

    // POST: Categories/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name,Type")] Category category)
    {
        var userId = _userManager.GetUserId(User);

        if (!string.IsNullOrWhiteSpace(category.Name))
        {
            var normalizedName = category.Name.Trim().ToLowerInvariant();

            // Загружаем все доступные категории в память (SQLite плохо делает LOWER для кириллицы)
            var allCategories = await _context.Categories
                .Where(c => c.IsSystem || c.UserId == userId)
                .ToListAsync();

            var exists = allCategories.Any(c =>
                c.Type == category.Type &&
                c.Name.Trim().ToLowerInvariant() == normalizedName);

            if (exists)
                ModelState.AddModelError(nameof(Category.Name),
                    "Категория с таким названием и типом уже существует");
        }

        if (ModelState.IsValid)
        {
            category.Name = category.Name.Trim();
            category.IsSystem = false;
            category.UserId = userId;
            _context.Add(category);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
        return View(category);
    }

    // GET: Categories/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();
        var userId = _userManager.GetUserId(User);

        var category = await _context.Categories
            .FirstOrDefaultAsync(c => c.Id == id && !c.IsSystem && c.UserId == userId);
        if (category == null) return NotFound();

        return View(category);
    }

    // POST: Categories/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Name,Type")] Category category)
    {
        if (id != category.Id) return NotFound();

        var userId = _userManager.GetUserId(User);

        var existing = await _context.Categories
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == id && !c.IsSystem && c.UserId == userId);
        if (existing == null) return NotFound();

        if (!string.IsNullOrWhiteSpace(category.Name))
        {
            var normalizedName = category.Name.Trim().ToLowerInvariant();

            var allCategories = await _context.Categories
                .Where(c => c.Id != category.Id && (c.IsSystem || c.UserId == userId))
                .ToListAsync();

            var exists = allCategories.Any(c =>
                c.Type == category.Type &&
                c.Name.Trim().ToLowerInvariant() == normalizedName);

            if (exists)
                ModelState.AddModelError(nameof(Category.Name),
                    "Категория с таким названием и типом уже существует");
        }

        if (ModelState.IsValid)
        {
            category.Name = category.Name.Trim();
            category.IsSystem = false;
            category.UserId = userId;
            _context.Update(category);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
        return View(category);
    }

    // POST: Categories/Delete
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var userId = _userManager.GetUserId(User);

        var category = await _context.Categories
            .FirstOrDefaultAsync(c => c.Id == id && !c.IsSystem && c.UserId == userId);

        if (category == null)
        {
            TempData["ErrorMessage"] = "Категория не найдена или является системной.";
            return RedirectToAction(nameof(Index));
        }

        try
        {
            _context.Categories.Remove(category);
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            TempData["ErrorMessage"] =
                "Невозможно удалить категорию: она используется в операциях или бюджетах.";
        }

        return RedirectToAction(nameof(Index));
    }
}