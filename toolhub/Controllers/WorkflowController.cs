using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using toolhub.Data;

[Authorize]
public class WorkflowController : Controller
{
    private readonly IWorkflowRepository _workflowRepository;
    private readonly IToolRepository _toolRepository;
    private readonly IWorkflowUpvoteRepository _upvoteRepository;

    public WorkflowController(
        IWorkflowRepository workflowRepository,
        IToolRepository toolRepository,
        IWorkflowUpvoteRepository upvoteRepository)
    {
        _upvoteRepository = upvoteRepository;
        _workflowRepository = workflowRepository;
        _toolRepository = toolRepository;
    }

    [AllowAnonymous]
    public async Task<IActionResult> Index()
    {
        var json = HttpContext.Session.GetString("RecentWorkflows");
        ViewBag.RecentWorkflows = string.IsNullOrEmpty(json)
            ? new List<RecentWorkflow>()
            : JsonSerializer.Deserialize<List<RecentWorkflow>>(json);

        var workflows = await _workflowRepository.GetPublicAsync();
        return View(workflows);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        ViewBag.Tools = await _toolRepository.GetAllAsync();
        ViewBag.IsViewOnly = false;
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> Create(string Title, string Description, string GraphJson, string? ToolIds, Visibility Visibility = Visibility.PRIVATE)
    {
        string? userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null) return Unauthorized();

        var workflow = new Workflow
        {
            Title = Title,
            Description = Description,
            GraphJson = GraphJson ?? string.Empty,
            UserId = userId,
            Visibility = Visibility,
            CreatedAt = DateTime.UtcNow
        };

        var toolList = string.IsNullOrWhiteSpace(ToolIds)
            ? new List<int>()
            : ToolIds.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(int.Parse).ToList();

        await _workflowRepository.AddWorkflowWithToolsAsync(toolList, workflow);
        return Visibility == Visibility.PRIVATE
            ? Redirect("/Identity/Account/Manage")
            : RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var workflow = await _workflowRepository.GetByIdAsync(id);
        if (workflow == null) return NotFound();

        string? userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (workflow.UserId != userId) return Forbid();

        ViewBag.Page = "Edit";
        ViewBag.IsViewOnly = false;
        ViewBag.Tools = await _toolRepository.GetAllAsync();
        return View("Create", workflow);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int Id, string Title, string Description, string GraphJson, string? ToolIds, Visibility Visibility)
    {
        var existing = await _workflowRepository.GetByIdAsync(Id);
        if (existing == null) return NotFound();

        string? userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (existing.UserId != userId) return Forbid();

        existing.Title = Title;
        existing.Description = Description;
        existing.GraphJson = GraphJson ?? string.Empty;
        existing.Visibility = Visibility;

        var toolList = string.IsNullOrWhiteSpace(ToolIds)
            ? new List<int>()
            : ToolIds.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(int.Parse).ToList();

        await _workflowRepository.UpdateWorkflowWithToolsAsync(toolList, existing);
        return Redirect("/Identity/Account/Manage");
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id, string? returnUrl = null)
    {
        var existing = await _workflowRepository.GetByIdAsync(id);
        if (existing == null) return NotFound();

        string? userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (existing.UserId != userId) return Forbid();

        await _workflowRepository.DeleteWorkflowlinks(id);
        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl);
        }
        return Redirect("/Identity/Account/Manage");
    }

    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var workflow = await _workflowRepository.GetByIdAsync(id);
        if (workflow == null) return NotFound();

        string? userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (workflow.Visibility == Visibility.PRIVATE && workflow.UserId != userId)
        {
            return Forbid();
        }

        var json = HttpContext.Session.GetString("RecentWorkflows");
        var recent = string.IsNullOrEmpty(json)
            ? new List<RecentWorkflow>()
            : JsonSerializer.Deserialize<List<RecentWorkflow>>(json) ?? new List<RecentWorkflow>();

        recent.RemoveAll(w => w.Id == workflow.Id);
        recent.Insert(0, new RecentWorkflow(workflow.Id, workflow.Title));
        if (recent.Count > 5) recent = recent.Take(5).ToList();

        HttpContext.Session.SetString("RecentWorkflows", JsonSerializer.Serialize(recent));

        ViewBag.Tools = await _toolRepository.GetAllAsync();
        ViewBag.UpvoteCount = await _upvoteRepository.GetWorkflowUpvoteCount(id);
        ViewBag.HasUpvoted = userId != null && await _upvoteRepository.GetUpvote(id, userId) != null;
        return View(workflow);
    }

    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> Search(string? term)
    {
        var workflows = await _workflowRepository.SearchPublicAsync(term);
        return PartialView("_WorkflowTablePartial", workflows);
    }
}

public record RecentWorkflow(int Id, string Title);
