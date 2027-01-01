using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using FinanceTracker.Data;
using FinanceTracker.Models;
using FinanceTracker.Services;
using FinanceTracker.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FinanceTracker.Controllers;

[Authorize]
public class ImportController : Controller
{
    private const long MaxFileSizeBytes = 5 * 1024 * 1024; // 5 МБ

    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly CsvImportService _csvService;
    private readonly AccountService _accountService;

    public ImportController(ApplicationDbContext context,
                            UserManager<ApplicationUser> userManager,
                            CsvImportService csvService,
                            AccountService accountService)
    {
        _context = context;
        _userManager = userManager;
        _csvService = csvService;
        _accountService = accountService;
    }


    // GET: Import
    public IActionResult Index()
    {
        return View(new ImportViewModel());
    }

    // POST: Import/Upload
    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(MaxFileSizeBytes)]
    public async Task<IActionResult> Upload(IFormFile file)
    {
        if (file == null || file.Length == 0)
        {
            return View("Index", new ImportViewModel { Error = "Файл не выбран или пуст." });
        }

        if (file.Length > MaxFileSizeBytes)
        {
            return View("Index", new ImportViewModel
            {
                Error = $"Файл слишком большой ({file.Length / 1024 / 1024} МБ). Максимум — 5 МБ."
            });
        }

        if (!file.FileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
        {
            return View("Index", new ImportViewModel
            {
                Error = "Поддерживаются только CSV-файлы (.csv)."
            });
        }

        // Читаем байты и декодируем (UTF-8 / UTF-16 BOM / Windows-1251)
        byte[] bytes;
        using (var ms = new MemoryStream())
        {
            await file.CopyToAsync(ms);
            bytes = ms.ToArray();
        }

        string content;
        try
        {
            content = _csvService.Decode(bytes);
        }
        catch (Exception ex)
        {
            return View("Index", new ImportViewModel
            {
                Error = $"Не удалось определить кодировку файла: {ex.Message}"
            });
        }

        List<ImportRow> rows;
        try
        {
            rows = _csvService.Parse(content);
        }
        catch (Exception ex)
        {
            return View("Index", new ImportViewModel
            {
                Error = $"Ошибка парсинга CSV: {ex.Message}"
            });
        }

        if (!rows.Any())
        {
            return View("Index", new ImportViewModel
            {
                Error = "Не удалось распарсить файл. Проверьте формат (дата;сумма;описание) и кодировку."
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
    public async Task<IActionResult> Confirm(List<ImportRowInput> rows, string? fileName)
    {
        var userId = _userManager.GetUserId(User);
        await _accountService.EnsureDefaultAccountsAsync(userId);
        var mainAccount = await _accountService.GetDefaultAccountAsync(userId);
        if (mainAccount == null)
        {
            TempData["ErrorMessage"] = "Не найден основной счёт для импорта.";
            return RedirectToAction("Index", "Transactions");
        }

        if (rows == null || !rows.Any())
        {
            TempData["ErrorMessage"] = "Нет строк для импорта.";
            return RedirectToAction("Index", "Transactions");
        }

        var skipReasons = new List<string>();
        var toImport = new List<(ImportRowInput Row, decimal Amount)>();

        // 1) Отбираем строки и парсим сумму вручную
        foreach (var r in rows)
        {
            if (!r.Include)
            {
                skipReasons.Add($"Строка {r.Index + 1}: исключена пользователем");
                continue;
            }

            var amountStr = (r.Amount ?? string.Empty)
                .Replace(" ", "")
                .Replace("\u00A0", "")
                .Replace("\u202F", "")
                .Replace(",", ".")
                .Trim();

            if (!decimal.TryParse(amountStr, NumberStyles.Any,
                    CultureInfo.InvariantCulture, out var amount) || amount <= 0)
            {
                skipReasons.Add($"Строка {r.Index + 1}: сумма должна быть больше нуля");
                continue;
            }

            if (r.CategoryId == null)
            {
                skipReasons.Add($"Строка {r.Index + 1}: не выбрана категория");
                continue;
            }

            toImport.Add((r, amount));
        }

        if (!toImport.Any())
        {
            TempData["SuccessMessage"] = "Импортировано: 0.";
            TempData["ErrorMessage"] = "Ни одна строка не подходит для импорта.";
            if (skipReasons.Any())
                TempData["ImportSkipped"] = string.Join("\n", skipReasons.Take(30));
            return RedirectToAction("Index", "Transactions");
        }

        // 2) Проверка категорий (принадлежность / системность) — одним запросом
        var categoryIds = toImport
            .Where(x => x.Row.CategoryId.HasValue)
            .Select(x => x.Row.CategoryId!.Value)
            .Distinct()
            .ToList();

        var allowedCategoryIds = await _context.Categories
            .Where(c => categoryIds.Contains(c.Id) && (c.UserId == userId || c.UserId == null))
            .Select(c => c.Id)
            .ToListAsync();

        var allowedSet = allowedCategoryIds.ToHashSet();

        var filtered = new List<(ImportRowInput Row, decimal Amount)>();
        foreach (var x in toImport)
        {
            if (x.Row.CategoryId.HasValue && allowedSet.Contains(x.Row.CategoryId.Value))
                filtered.Add(x);
            else
                skipReasons.Add($"Строка {x.Row.Index + 1}: категория недоступна");
        }
        toImport = filtered;

        if (!toImport.Any())
        {
            TempData["SuccessMessage"] = "Импортировано: 0.";
            TempData["ErrorMessage"] = "Ни одна строка не подходит для импорта (категории недоступны).";
            if (skipReasons.Any())
                TempData["ImportSkipped"] = string.Join("\n", skipReasons.Take(30));
            return RedirectToAction("Index", "Transactions");
        }

        // 3) Хэши строк и один запрос на существующие дубликаты
        var hashByRow = toImport.ToDictionary(x => x.Row, x => ComputeHash(x.Row, x.Amount));
        var hashes = hashByRow.Values.Distinct().ToList();

        var existingHashes = await _context.Transactions
            .Where(t => t.UserId == userId
                        && t.ImportRowHash != null
                        && hashes.Contains(t.ImportRowHash))
            .Select(t => t.ImportRowHash!)
            .ToListAsync();

        var existingSet = existingHashes.ToHashSet();

        // 4) Вставка в транзакции БД
        var batchId = Guid.NewGuid();
        int created = 0;

        await using var dbTx = await _context.Database.BeginTransactionAsync();
        try
        {
            foreach (var x in toImport)
            {
                var hash = hashByRow[x.Row];

                if (existingSet.Contains(hash))
                {
                    skipReasons.Add($"Строка {x.Row.Index + 1}: дубликат (уже есть)");
                    continue;
                }

                _context.Transactions.Add(new Transaction
                {
                    Amount = x.Amount,
                    Date = x.Row.Date,
                    Type = x.Row.Type,
                    CategoryId = x.Row.CategoryId,
                    Description = x.Row.Description,
                    UserId = userId,
                    AccountId = mainAccount.Id,
                    ImportBatchId = batchId,
                    ImportRowHash = hash
                });

                existingSet.Add(hash); // защита от дублей внутри файла
                created++;
            }

            await _context.SaveChangesAsync();
            await dbTx.CommitAsync();
        }
        catch (Exception ex)
        {
            await dbTx.RollbackAsync();
            TempData["ErrorMessage"] = $"Ошибка импорта, изменения отменены: {ex.Message}";
            return RedirectToAction("Index", "Transactions");
        }

        // 5) Итоги
        TempData["SuccessMessage"] = $"Импортировано: {created}. Пропущено: {skipReasons.Count}.";
        if (skipReasons.Any())
            TempData["ImportSkipped"] = string.Join("\n", skipReasons.Take(30));

        return RedirectToAction("Index", "Transactions");
    }

    private static string ComputeHash(ImportRowInput row, decimal amount)
    {
        var normalized =
            $"{row.Date:yyyy-MM-dd}|{amount:0.00}|{row.Type}|{(row.Description ?? string.Empty).Trim().ToLowerInvariant()}";

        var bytes = Encoding.UTF8.GetBytes(normalized);
        var hash = SHA256.HashData(bytes);
        return Convert.ToHexString(hash);
    }
}