using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using FinanceTracker.Data;
using FinanceTracker.Models;
using FinanceTracker.Services;
using FinanceTracker.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FinanceTracker.Controllers;

[Authorize]
public class ImportController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly CsvImportService _csvService;

    public ImportController(ApplicationDbContext context,
                            UserManager<ApplicationUser> userManager,
                            CsvImportService csvService)
    {
        _context = context;
        _userManager = userManager;
        _csvService = csvService;
    }

    // GET: Import
    public IActionResult Index()
    {
        return View(new ImportViewModel());
    }

    // POST: Import/Upload
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Upload(IFormFile file)
    {
        if (file == null || file.Length == 0)
        {
            return View("Index", new ImportViewModel { Error = "Файл не выбран или пуст." });
        }

        if (!file.FileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
        {
            return View("Index", new ImportViewModel { Error = "Поддерживаются только CSV-файлы." });
        }

        string content;
        using (var reader = new StreamReader(file.OpenReadStream(), System.Text.Encoding.UTF8))
        {
            content = await reader.ReadToEndAsync();
        }

        var rows = _csvService.Parse(content);

        if (!rows.Any())
        {
            return View("Index", new ImportViewModel
            {
                Error = "Не удалось распарсить файл. Проверьте формат (дата;сумма;описание)."
            });
        }

        var userId = _userManager.GetUserId(User);
        var categories = await _context.Categories
            .Where(c => c.UserId == userId || c.UserId == null)
            .OrderBy(c => c.Type).ThenBy(c => c.Name)
            .ToListAsync();

        // Автоподстановка категории по типу (первая подходящая)
        foreach (var row in rows)
        {
            var defaultCat = categories.FirstOrDefault(c => c.Type == row.Type);
            if (defaultCat != null) row.CategoryId = defaultCat.Id;
        }

        var vm = new ImportViewModel
        {
            Rows = rows,
            Categories = categories,
            FileName = file.FileName
        };

        return View("Preview", vm);
    }

    // POST: Import/Confirm
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Confirm(
        List<ImportRow> rows,
        string? fileName)
    {
        var userId = _userManager.GetUserId(User);
        var created = 0;

        foreach (var row in rows)
        {
            if (!row.Include) continue;
            if (row.CategoryId == null) continue;

            // Проверка: категория принадлежит пользователю или системная
            var category = await _context.Categories
                .FirstOrDefaultAsync(c => c.Id == row.CategoryId
                                       && (c.UserId == userId || c.UserId == null));
            if (category == null) continue;

            // Простейшая защита от дубликатов: та же дата + сумма + описание + тип
            var exists = await _context.Transactions.AnyAsync(t =>
                t.UserId == userId &&
                t.Date == row.Date &&
                t.Amount == row.Amount &&
                t.Type == row.Type &&
                t.Description == row.Description);

            if (exists) continue;

            var tx = new Transaction
            {
                Amount = row.Amount,
                Date = row.Date,
                Type = row.Type,
                CategoryId = row.CategoryId,
                Description = row.Description,
                UserId = userId
            };
            _context.Transactions.Add(tx);
            created++;
        }

        await _context.SaveChangesAsync();
        TempData["SuccessMessage"] = $"Импортировано транзакций: {created}.";
        return RedirectToAction("Index", "Transactions");
    }
}