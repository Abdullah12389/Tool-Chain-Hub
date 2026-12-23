using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using toolhub.Areas.Admin.Models;
using toolhub.Data;
using toolhub.Hubs;
using toolhub.Services;

namespace toolhub.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Policy = "AdminPageAccess")]
public class DashboardController : Controller
{
    private const int PageSize = 50;
    private const string ContributorClaimType = "ContributorAccess";
    private static readonly string[] AllowedContributorClaims = ["Owner", "Editor", "Resolver"];

    private readonly IWorkflowRepository _workflowRepository;
    private readonly IToolRepository _toolRepository;
    private readonly IIssueRepository _issueRepository;
    private readonly INotificationRepository _notificationRepository;
    private readonly IUserRepository _userRepository;
    private readonly IHubContext<NotificationHub> _hubContext;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly CacheKeyHelper _cacheHelper;

    public DashboardController(
        IWorkflowRepository workflowRepository,
        IToolRepository toolRepository,
        IIssueRepository issueRepository,
        INotificationRepository notificationRepository,
        IUserRepository userRepository,
        IHubContext<NotificationHub> hubContext,
        UserManager<ApplicationUser> userManager,
        CacheKeyHelper cacheHelper)
    {
        _workflowRepository = workflowRepository;
        _toolRepository = toolRepository;
        _issueRepository = issueRepository;
        _notificationRepository = notificationRepository;
        _userRepository = userRepository;
        _hubContext = hubContext;
        _userManager = userManager;
        _cacheHelper = cacheHelper;
    }

    public async Task<IActionResult> Index()
    {
        ViewBag.WorkflowCount = await _workflowRepository.GetCountAsync();
        ViewBag.ToolCount = await _toolRepository.GetCountAsync();
        ViewBag.IssueCount = await _issueRepository.GetCountAsync();
        ViewBag.UnverifiedWorkflows = await _workflowRepository.GetUnverifiedCountAsync();
        ViewBag.UserCount = await _userRepository.GetCountAsync();

        return View();
    }

    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> Users(int page = 0, string? term = null)
    {
        if (page < 0) page = 0;
        var users = await _cacheHelper.GetOrSetAsync(
            _cacheHelper.AdminUsersPageKey(page, term),
            () => _userRepository.GetPagedAsync(page * PageSize, PageSize, term));

        ViewBag.Page = page;
        ViewBag.PageSize = PageSize;
        ViewBag.SearchTerm = term ?? string.Empty;
        ViewBag.TotalCount = await _userRepository.GetCountAsync(term);
        return View(users);
    }

    [HttpGet]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> SearchUsers(string? term = null, int page = 0)
    {
        if (page < 0) page = 0;
        var users = await _cacheHelper.GetOrSetAsync(
            _cacheHelper.AdminUsersPageKey(page, term),
            () => _userRepository.GetPagedAsync(page * PageSize, PageSize, term));

        ViewBag.Page = page;
        ViewBag.PageSize = PageSize;
        ViewBag.SearchTerm = term ?? string.Empty;
        ViewBag.TotalCount = await _userRepository.GetCountAsync(term);
        return PartialView("_UserTablePartial", users);
    }

    [HttpPost]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> EditUserRole(string userId, string role)
    {
        string[] allowedRoles = ["User", "Collaborator", "Admin"];
        if (!allowedRoles.Contains(role))
        {
            return BadRequest("Invalid role.");
        }

        var user = await _userManager.FindByIdAsync(userId);
        if (user == null) return NotFound();

        var currentRoles = await _userManager.GetRolesAsync(user);
        if (currentRoles.Count > 0)
        {
            await _userManager.RemoveFromRolesAsync(user, currentRoles);
        }
        await _userManager.AddToRoleAsync(user, role);
        await _userManager.UpdateSecurityStampAsync(user);
        await _cacheHelper.InvalidateAdminUsersAsync();

        return RedirectToAction(nameof(Users));
    }

    [HttpGet]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> EditUserClaims(string userId)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user == null) return NotFound();

        var currentClaims = await _userManager.GetClaimsAsync(user);
        var currentValues = currentClaims
            .Where(c => c.Type == ContributorClaimType)
            .Select(c => c.Value)
            .ToHashSet(StringComparer.Ordinal);

        ViewBag.UserId = user.Id;
        ViewBag.UserEmail = user.Email ?? user.UserName ?? user.Id;
        ViewBag.AllClaims = AllowedContributorClaims;
        ViewBag.SelectedClaims = currentValues;
        return View();
    }

    [HttpPost]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> EditUserClaims(string userId, List<string>? selectedClaims)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user == null) return NotFound();

        var selected = (selectedClaims ?? [])
            .Where(v => AllowedContributorClaims.Contains(v))
            .Distinct(StringComparer.Ordinal)
            .ToHashSet(StringComparer.Ordinal);

        var currentClaims = (await _userManager.GetClaimsAsync(user))
            .Where(c => c.Type == ContributorClaimType)
            .ToList();

        var currentValues = currentClaims
            .Select(c => c.Value)
            .ToHashSet(StringComparer.Ordinal);

        foreach (var value in selected.Except(currentValues))
        {
            await _userManager.AddClaimAsync(user, new Claim(ContributorClaimType, value));
        }

        foreach (var claim in currentClaims.Where(c => !selected.Contains(c.Value)))
        {
            await _userManager.RemoveClaimAsync(user, claim);
        }

        await _userManager.UpdateSecurityStampAsync(user);
        await _cacheHelper.InvalidateAdminUsersAsync();

        return RedirectToAction(nameof(Users));
    }

    [HttpPost]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> DeleteUser(string userId)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user == null) return NotFound();

        var currentAdminId = _userManager.GetUserId(User);
        if (user.Id == currentAdminId)
        {
            TempData["AdminError"] = "You cannot delete your own active Admin account.";
            return RedirectToAction(nameof(Users));
        }

        await _userManager.DeleteAsync(user);
        await _cacheHelper.InvalidateAdminUsersAsync();
        return RedirectToAction(nameof(Users));
    }

    public async Task<IActionResult> Workflows()
    {
        var workflows = await _workflowRepository.GetAllAsync();
        return View(workflows);
    }

    [HttpPost]
    public async Task<IActionResult> ToggleVerifyWorkflow(int id)
    {
        var workflow = await _workflowRepository.GetByIdAsync(id);
        if (workflow == null) return NotFound();

        workflow.IsVerified = !workflow.IsVerified;
        await _workflowRepository.UpdateAsync(workflow);
        await _cacheHelper.InvalidateWorkflowsAsync();
        return RedirectToAction(nameof(Workflows));
    }

    public async Task<IActionResult> Tools()
    {
        var tools = await _toolRepository.GetAllAsync();
        return View(tools);
    }

    [HttpPost]
    public async Task<IActionResult> ToggleVerifyTool(int id)
    {
        var tool = await _toolRepository.GetByIdAsync(id);
        if (tool == null) return NotFound();

        tool.IsVerified = !tool.IsVerified;
        await _toolRepository.UpdateAsync(tool);
        await _cacheHelper.InvalidateToolsAsync();

        if (tool.IsVerified)
        {
            var notification = new Notification
            {
                UserId = tool.UserId,
                Content = $"Your tool '{tool.Name}' has been verified by an Admin!",
                IsRead = false,
                CreatedAt = DateTime.UtcNow
            };
            await _notificationRepository.AddAsync(notification);
            await _hubContext.Clients.User(tool.UserId).SendAsync("ReceiveNotification", notification.Content);
        }

        return RedirectToAction(nameof(Tools));
    }
}
