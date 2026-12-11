using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using toolhub.Data;
using toolhub.Hubs;

namespace toolhub.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class DashboardController : Controller
{
    private readonly IWorkflowRepository _workflowRepository;
    private readonly IToolRepository _toolRepository;
    private readonly IIssueRepository _issueRepository;
    private readonly INotificationRepository _notificationRepository;
    private readonly IHubContext<NotificationHub> _hubContext;

    public DashboardController(
        IWorkflowRepository workflowRepository,
        IToolRepository toolRepository,
        IIssueRepository issueRepository,
        INotificationRepository notificationRepository,
        IHubContext<NotificationHub> hubContext)
    {
        _workflowRepository = workflowRepository;
        _toolRepository = toolRepository;
        _issueRepository = issueRepository;
        _notificationRepository = notificationRepository;
        _hubContext = hubContext;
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

        return View();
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
