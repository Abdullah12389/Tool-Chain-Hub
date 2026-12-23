using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using toolhub.Data;
using toolhub.Services;

[Authorize]
public class WorkflowController : Controller
{
    private const int PageSize = 50;
    private readonly IWorkflowRepository _workflowRepository;
    private readonly IToolRepository _toolRepository;
    private readonly IWorkflowUpvoteRepository _upvoteRepository;
    private readonly IContributorsRepository _contributorsRepository;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly CacheKeyHelper _cacheHelper;

    public WorkflowController(
        IWorkflowRepository workflowRepository,
        IToolRepository toolRepository,
        IWorkflowUpvoteRepository upvoteRepository,
        IContributorsRepository contributorsRepository,
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        CacheKeyHelper cacheHelper)
    {
        _upvoteRepository = upvoteRepository;
        _workflowRepository = workflowRepository;
        _toolRepository = toolRepository;
        _contributorsRepository = contributorsRepository;
        _userManager = userManager;
        _signInManager = signInManager;
        _cacheHelper = cacheHelper;
    }

    [AllowAnonymous]
    public async Task<IActionResult> Index(int page = 0)
    {
        if (page < 0) page = 0;
        var json = HttpContext.Session.GetString("RecentWorkflows");
        ViewBag.RecentWorkflows = string.IsNullOrEmpty(json)
            ? new List<RecentWorkflow>()
            : JsonSerializer.Deserialize<List<RecentWorkflow>>(json);

        var workflows = await _cacheHelper.GetOrSetAsync(
            _cacheHelper.WorkflowsPageKey(page),
            () => _workflowRepository.GetPublicPagedAsync(page * PageSize, PageSize));

        ViewBag.Page = page;
        ViewBag.PageSize = PageSize;
        ViewBag.TotalCount = await _workflowRepository.GetPublicCountAsync();
        return View(workflows);
    }

    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> Page(int page = 0)
    {
        if (page < 0) page = 0;
        var workflows = await _cacheHelper.GetOrSetAsync(
            _cacheHelper.WorkflowsPageKey(page),
            () => _workflowRepository.GetPublicPagedAsync(page * PageSize, PageSize));

        ViewBag.Page = page;
        ViewBag.PageSize = PageSize;
        ViewBag.TotalCount = await _workflowRepository.GetPublicCountAsync();
        return PartialView("_WorkflowTablePartial", workflows);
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
            IsVerified = User.IsInRole("Collaborator"),
            CreatedAt = DateTime.UtcNow
        };

        var toolList = string.IsNullOrWhiteSpace(ToolIds)
            ? new List<int>()
            : ToolIds.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(int.Parse).ToList();

        await _workflowRepository.AddWorkflowWithToolsAsync(toolList, workflow);

        var user = await _userManager.FindByIdAsync(userId);
        if (user != null)
        {
            var claims = await _userManager.GetClaimsAsync(user);
            if (!claims.Any(c => c.Type == "ContributorAccess" && c.Value == "Owner"))
            {
                await _userManager.AddClaimAsync(user, new Claim("ContributorAccess", "Owner"));
                await _userManager.UpdateSecurityStampAsync(user);
                await _signInManager.RefreshSignInAsync(user);
            }
        }

        await _cacheHelper.InvalidateWorkflowsAsync();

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
        bool canEdit = userId != null && workflow.UserId == userId;
        if (!canEdit && userId != null)
        {
            var contrib = await _contributorsRepository.GetByUserAndWorkflowAsync(userId, workflow.Id);
            canEdit = contrib != null && (contrib.AccessLevel == ContributorAccessLevel.Owner || contrib.AccessLevel == ContributorAccessLevel.Editor);
        }
        if (!canEdit) return Forbid();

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
        bool canEdit = userId != null && existing.UserId == userId;
        if (!canEdit && userId != null)
        {
            var contrib = await _contributorsRepository.GetByUserAndWorkflowAsync(userId, existing.Id);
            canEdit = contrib != null && (contrib.AccessLevel == ContributorAccessLevel.Owner || contrib.AccessLevel == ContributorAccessLevel.Editor);
        }
        if (!canEdit) return Forbid();

        existing.Title = Title;
        existing.Description = Description;
        existing.GraphJson = GraphJson ?? string.Empty;
        existing.Visibility = Visibility;

        var toolList = string.IsNullOrWhiteSpace(ToolIds)
            ? new List<int>()
            : ToolIds.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(int.Parse).ToList();

        await _workflowRepository.UpdateWorkflowWithToolsAsync(toolList, existing);
        await _cacheHelper.InvalidateWorkflowsAsync();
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
        await _cacheHelper.InvalidateWorkflowsAsync();

        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl);
        }
        return Redirect("/Identity/Account/Manage");
    }

    [AllowAnonymous]
    [HttpGet]
    [ResponseCache(Duration = 1200, Location = ResponseCacheLocation.Client, VaryByQueryKeys = new[] { "id" })]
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

        bool canEdit = userId != null && workflow.UserId == userId;
        if (!canEdit && userId != null)
        {
            var contrib = await _contributorsRepository.GetByUserAndWorkflowAsync(userId, workflow.Id);
            canEdit = contrib != null && (contrib.AccessLevel == ContributorAccessLevel.Owner || contrib.AccessLevel == ContributorAccessLevel.Editor);
        }

        ViewBag.Tools = await _toolRepository.GetAllAsync();
        ViewBag.UpvoteCount = await _upvoteRepository.GetWorkflowUpvoteCount(id);
        ViewBag.HasUpvoted = userId != null && await _upvoteRepository.GetUpvote(id, userId) != null;
        ViewBag.CanEdit = canEdit;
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
