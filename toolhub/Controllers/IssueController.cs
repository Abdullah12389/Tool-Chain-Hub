using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using toolhub.Data;
using toolhub.Hubs;
using toolhub.Services;

[Authorize]
public class IssueController : Controller
{
    private const int PageSize = 50;
    private readonly IIssueRepository _issueRepository;
    private readonly IWorkflowRepository _workflowRepository;
    private readonly INotificationRepository _notificationRepository;
    private readonly IHubContext<NotificationHub> _hubContext;
    private readonly CacheKeyHelper _cacheHelper;

    public IssueController(
        IIssueRepository issueRepository,
        IWorkflowRepository workflowRepository,
        INotificationRepository notificationRepository,
        IHubContext<NotificationHub> hubContext,
        CacheKeyHelper cacheHelper)
    {
        _issueRepository = issueRepository;
        _workflowRepository = workflowRepository;
        _notificationRepository = notificationRepository;
        _hubContext = hubContext;
        _cacheHelper = cacheHelper;
    }

    [HttpPost]
    public async Task<IActionResult> Create(string Title, string Desciption, int WorkflowId)
    {
        string? userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null) return Unauthorized();

        var workflow = await _workflowRepository.GetByIdAsync(WorkflowId);
        if (workflow == null) return NotFound();

        var issue = new Issue
        {
            Title = Title,
            Desciption = Desciption,
            WorkflowId = WorkflowId,
            UserId = userId,
            Status = Status.INITIATED,
            CreatedAt = DateTime.UtcNow
        };

        await _issueRepository.AddAsync(issue);
        await _cacheHelper.InvalidateIssuesAsync(WorkflowId);
        await _hubContext.Clients.All.SendAsync("ReceiveNewIssue", WorkflowId, Title);

        if (workflow.UserId != userId)
        {
            var notification = new Notification
            {
                UserId = workflow.UserId,
                Content = $"New issue reported on '{workflow.Title}': {Title}",
                IsRead = false,
                CreatedAt = DateTime.UtcNow
            };
            await _notificationRepository.AddAsync(notification);
            await _hubContext.Clients.User(workflow.UserId).SendAsync("ReceiveNotification", notification.Content);
        }

        return RedirectToAction(nameof(Index), new { workflowId = WorkflowId });
    }

    public async Task<IActionResult> Index(int workflowId, int page = 0)
    {
        if (page < 0) page = 0;
        var workflow = await _workflowRepository.GetByIdAsync(workflowId);
        if (workflow == null) return NotFound();

        string? userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (workflow.Visibility == Visibility.PRIVATE && workflow.UserId != userId)
        {
            return Forbid();
        }

        ViewBag.isOwner = workflow.UserId == userId;
        ViewBag.WorkflowId = workflowId;
        ViewBag.WorkflowTitle = workflow.Title;
        ViewBag.Page = page;
        ViewBag.PageSize = PageSize;
        ViewBag.TotalCount = await _issueRepository.GetCountByWorkflowIdAsync(workflowId);

        var workflowIssues = await _cacheHelper.GetOrSetAsync(
            _cacheHelper.IssuesPageKey(workflowId, page),
            () => _issueRepository.GetByWorkflowIdPagedAsync(workflowId, page * PageSize, PageSize));

        return View(workflowIssues);
    }

    [HttpGet]
    public async Task<IActionResult> Create(int? workflowId = null)
    {
        if (!workflowId.HasValue || workflowId.Value <= 0)
        {
            return RedirectToAction("Index", "Workflow");
        }

        var workflow = await _workflowRepository.GetByIdAsync(workflowId.Value);
        if (workflow == null) return NotFound();

        ViewBag.SelectedWorkflowId = workflow.Id;
        ViewBag.WorkflowTitle = workflow.Title;
        return View();
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var issue = await _issueRepository.GetByIdAsync(id);
        if (issue == null) return NotFound();

        string? userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (issue.UserId != userId) return Forbid();

        var workflow = await _workflowRepository.GetByIdAsync(issue.WorkflowId);
        ViewBag.Page = "Edit";
        ViewBag.SelectedWorkflowId = issue.WorkflowId;
        ViewBag.WorkflowTitle = workflow?.Title ?? $"Workflow #{issue.WorkflowId}";
        return View("Create", issue);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int Id, string Title, string Desciption, int WorkflowId)
    {
        var existing = await _issueRepository.GetByIdAsync(Id);
        if (existing == null) return NotFound();

        string? userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (existing.UserId != userId) return Forbid();

        existing.Title = Title;
        existing.Desciption = Desciption;
        existing.WorkflowId = WorkflowId;

        await _issueRepository.UpdateAsync(existing);
        await _cacheHelper.InvalidateIssuesAsync(existing.WorkflowId);
        return RedirectToAction(nameof(Index), new { workflowId = existing.WorkflowId });
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var existing = await _issueRepository.GetByIdAsync(id);
        if (existing == null) return NotFound();

        string? userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (existing.UserId != userId) return Forbid();

        int workflowId = existing.WorkflowId;
        await _issueRepository.DeleteAsync(id);
        await _cacheHelper.InvalidateIssuesAsync(workflowId);
        return RedirectToAction(nameof(Index), new { workflowId });
    }

    [HttpPost]
    public async Task<IActionResult> ToggleStatus(int id, string status, int wid)
    {
        string? userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var workflow = await _workflowRepository.GetByIdAsync(wid);
        if (workflow == null) return NotFound();

        if (workflow.UserId != userId)
        {
            return Forbid();
        }

        var issue = await _issueRepository.GetByIdAsync(id);
        if (issue == null) return NotFound();

        bool changed = await _issueRepository.ChangeStatus(id, status);
        if (changed)
        {
            await _cacheHelper.InvalidateIssuesAsync(wid);
        }

        if (changed && status.Equals("Resolved", StringComparison.OrdinalIgnoreCase) && issue.UserId != userId)
        {
            var notification = new Notification
            {
                UserId = issue.UserId,
                Content = $"Your issue #{issue.Id} ('{issue.Title}') on '{workflow.Title}' has been resolved.",
                IsRead = false,
                CreatedAt = DateTime.UtcNow
            };
            await _notificationRepository.AddAsync(notification);
            await _hubContext.Clients.User(issue.UserId).SendAsync("ReceiveNotification", notification.Content);
        }

        return RedirectToAction(nameof(Index), new { workflowId = wid });
    }
}
