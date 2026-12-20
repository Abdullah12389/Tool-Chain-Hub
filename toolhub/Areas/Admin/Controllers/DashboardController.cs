using System.Data;
using Dapper;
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
[Authorize(Roles = "Admin")]
public class DashboardController : Controller
{
    private const int PageSize = 50;
    private readonly IWorkflowRepository _workflowRepository;
    private readonly IToolRepository _toolRepository;
    private readonly IIssueRepository _issueRepository;
    private readonly INotificationRepository _notificationRepository;
    private readonly IHubContext<NotificationHub> _hubContext;
    private readonly IDbConnection _dbConnection;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly CacheKeyHelper _cacheHelper;

    public DashboardController(
        IWorkflowRepository workflowRepository,
        IToolRepository toolRepository,
        IIssueRepository issueRepository,
        INotificationRepository notificationRepository,
        IHubContext<NotificationHub> hubContext,
        IDbConnection dbConnection,
        UserManager<ApplicationUser> userManager,
        CacheKeyHelper cacheHelper)
    {
        _workflowRepository = workflowRepository;
        _toolRepository = toolRepository;
        _issueRepository = issueRepository;
        _notificationRepository = notificationRepository;
        _hubContext = hubContext;
        _dbConnection = dbConnection;
        _userManager = userManager;
        _cacheHelper = cacheHelper;
    }

    public async Task<IActionResult> Index()
    {
        var workflows = await _workflowRepository.GetAllAsync();
        var tools = await _toolRepository.GetAllAsync();
        var issues = await _issueRepository.GetAllAsync();

        ViewBag.WorkflowCount = workflows.Count();
        ViewBag.ToolCount = tools.Count();
        ViewBag.IssueCount = issues.Count();
        ViewBag.UnverifiedWorkflows = workflows.Count(w => !w.IsVerified);
        ViewBag.UserCount = await _dbConnection.ExecuteScalarAsync<int>("SELECT COUNT(Id) FROM AspNetUsers");

        return View();
    }

    public async Task<IActionResult> Users(int page = 0, string? term = null)
    {
        if (page < 0) page = 0;
        var users = await GetPagedUsersCachedAsync(page, term);

        ViewBag.Page = page;
        ViewBag.PageSize = PageSize;
        ViewBag.SearchTerm = term ?? string.Empty;
        ViewBag.TotalCount = await GetUsersCountAsync(term);
        return View(users);
    }

    [HttpGet]
    public async Task<IActionResult> SearchUsers(string? term = null, int page = 0)
    {
        if (page < 0) page = 0;
        var users = await GetPagedUsersCachedAsync(page, term);

        ViewBag.Page = page;
        ViewBag.PageSize = PageSize;
        ViewBag.SearchTerm = term ?? string.Empty;
        ViewBag.TotalCount = await GetUsersCountAsync(term);
        return PartialView("_UserTablePartial", users);
    }

    [HttpPost]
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
        await _cacheHelper.InvalidateAdminUsersAsync();

        return RedirectToAction(nameof(Users));
    }

    [HttpPost]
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

    private Task<List<AdminUserViewModel>> GetPagedUsersCachedAsync(int page, string? term)
    {
        return _cacheHelper.GetOrSetAsync(_cacheHelper.AdminUsersPageKey(page, term), async () =>
        {
            string? likeTerm = string.IsNullOrWhiteSpace(term) ? null : $"%{term.Trim()}%";
            const string sql = """
                SELECT u.Id,
                       COALESCE(u.Email, '') AS Email,
                       COALESCE(u.UserName, '') AS UserName,
                       COALESCE(MIN(r.Name), 'User') AS Role,
                       u.EmailConfirmed
                FROM AspNetUsers u
                LEFT JOIN AspNetUserRoles ur ON ur.UserId = u.Id
                LEFT JOIN AspNetRoles r ON r.Id = ur.RoleId
                WHERE (@Term IS NULL OR u.Email LIKE @Term OR u.UserName LIKE @Term)
                GROUP BY u.Id, u.Email, u.UserName, u.EmailConfirmed
                ORDER BY u.Email ASC, u.Id ASC
                OFFSET @Offset ROWS FETCH NEXT @Limit ROWS ONLY
                """;
            var rows = await _dbConnection.QueryAsync<AdminUserViewModel>(sql, new
            {
                Term = likeTerm,
                Offset = page * PageSize,
                Limit = PageSize
            });
            return rows.ToList();
        });
    }

    private Task<int> GetUsersCountAsync(string? term)
    {
        string? likeTerm = string.IsNullOrWhiteSpace(term) ? null : $"%{term.Trim()}%";
        const string sql = """
            SELECT COUNT(Id)
            FROM AspNetUsers
            WHERE (@Term IS NULL OR Email LIKE @Term OR UserName LIKE @Term)
            """;
        return _dbConnection.ExecuteScalarAsync<int>(sql, new { Term = likeTerm });
    }
}
