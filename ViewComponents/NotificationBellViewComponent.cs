using FinanceTracker.Services;
using FinanceTracker.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using FinanceTracker.Models;

namespace FinanceTracker.ViewComponents;

public class NotificationBellViewComponent : ViewComponent
{
    private readonly NotificationService _notificationService;
    private readonly UserManager<ApplicationUser> _userManager;

    public NotificationBellViewComponent(NotificationService notificationService,
                                         UserManager<ApplicationUser> userManager)
    {
        _notificationService = notificationService;
        _userManager = userManager;
    }

    public async Task<IViewComponentResult> InvokeAsync()
    {
        var userId = _userManager.GetUserId(UserClaimsPrincipal);
        if (string.IsNullOrEmpty(userId))
            return View(new List<NotificationViewModel>());

        var notifications = await _notificationService.GetForUserAsync(userId);
        return View(notifications);
    }
}