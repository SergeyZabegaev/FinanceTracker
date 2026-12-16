using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using FinanceTracker.Data;
using FinanceTracker.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FinanceTracker.Controllers;

[Authorize]
public class GoalsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public GoalsController(ApplicationDbContext context,
                           UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    // GET: Goals/Create
    public IActionResult Create()
    {
        return View();
    }

    // POST: Goals/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("Name,TargetAmount,Deadline,Description")] SavingsGoal goal)
    {
        if (ModelState.IsValid)
        {
            goal.UserId = _userManager.GetUserId(User);
            _context.Add(goal);
            await _context.SaveChangesAsync();
            return RedirectToAction("Index", "Savings");
        }
        return View(goal);
    }

    // GET: Goals/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();
        var userId = _userManager.GetUserId(User);

        var goal = await _context.SavingsGoals
            .FirstOrDefaultAsync(g => g.Id == id && g.UserId == userId);
        if (goal == null) return NotFound();

        return View(goal);
    }

    // POST: Goals/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id,
        [Bind("Id,Name,TargetAmount,Deadline,Description")] SavingsGoal goal)
    {
        if (id != goal.Id) return NotFound();

        var userId = _userManager.GetUserId(User);
        var existing = await _context.SavingsGoals
            .AsNoTracking()
            .FirstOrDefaultAsync(g => g.Id == id && g.UserId == userId);
        if (existing == null) return NotFound();

        if (ModelState.IsValid)
        {
            goal.UserId = userId;
            _context.Update(goal);
            await _context.SaveChangesAsync();
            return RedirectToAction("Index", "Savings");
        }
        return View(goal);
    }

    // POST: Goals/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var userId = _userManager.GetUserId(User);
        var goal = await _context.SavingsGoals
            .FirstOrDefaultAsync(g => g.Id == id && g.UserId == userId);

        if (goal != null)
        {
            _context.SavingsGoals.Remove(goal);
            await _context.SaveChangesAsync();
        }
        return RedirectToAction("Index", "Savings");
    }
}