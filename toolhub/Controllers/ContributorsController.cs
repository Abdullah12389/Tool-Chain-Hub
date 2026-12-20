using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using toolhub.Data;

[Authorize]
public class ContributorsController : Controller
{
    private readonly IContributorsRepository _contributorsRepository;
    private readonly IWorkflowRepository _workflowRepository;
    private readonly IIssueRepository _issueRepository;
    private readonly UserManager<ApplicationUser> _userManager;

    public ContributorsController(
        IContributorsRepository contributorsRepository,
        IWorkflowRepository workflowRepository,
        IIssueRepository issueRepository,
        UserManager<ApplicationUser> userManager)
    {
        _contributorsRepository = contributorsRepository;
        _workflowRepository = workflowRepository;
        _issueRepository = issueRepository;
        _userManager = userManager;
    }

    [HttpGet]
    public async Task<IActionResult> Index(int workflowId)
    {
        var workflow = await _workflowRepository.GetByIdAsync(workflowId);
        if (workflow == null) return NotFound();

        string? currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        bool isOwner = User.IsInRole("Admin") || workflow.UserId == currentUserId;
        if (!isOwner && !string.IsNullOrEmpty(currentUserId))
        {
            var selfContrib = await _contributorsRepository.GetByUserAndWorkflowAsync(currentUserId, workflowId);
            isOwner = selfContrib?.AccessLevel == ContributorAccessLevel.Owner;
        }

        ViewBag.Workflow = workflow;
        ViewBag.IsOwner = isOwner;
        var contributors = await _contributorsRepository.GetByWorkflowIdAsync(workflowId);
        return View(contributors);
    }

    [HttpPost]
    [Authorize(Policy = "ContributorOwner")]
    public async Task<IActionResult> UpdateAccess(int workflowId, string userId, ContributorAccessLevel accessLevel)
    {
        await _contributorsRepository.AddOrUpdateAsync(workflowId, userId, accessLevel);
        TempData["ContributorSuccess"] = $"Updated contributor access to {accessLevel}.";
        return RedirectToAction(nameof(Index), new { workflowId });
    }

    [HttpPost]
    [Authorize(Policy = "ContributorOwner")]
    public async Task<IActionResult> AddOrUpdate(int workflowId, string email, ContributorAccessLevel accessLevel)
    {
        var user = await _userManager.FindByEmailAsync(email.Trim());
        if (user == null)
        {
            TempData["ContributorError"] = $"No user found with email '{email}'.";
            return RedirectToAction(nameof(Index), new { workflowId });
        }

        await _contributorsRepository.AddOrUpdateAsync(workflowId, user.Id, accessLevel);
        TempData["ContributorSuccess"] = $"Updated {user.Email} access to {accessLevel}.";
        return RedirectToAction(nameof(Index), new { workflowId });
    }

    [HttpPost]
    [Authorize(Policy = "ContributorOwner")]
    public async Task<IActionResult> Remove(int workflowId, string userId)
    {
        await _contributorsRepository.RemoveAsync(workflowId, userId);
        return RedirectToAction(nameof(Index), new { workflowId });
    }

    [HttpPost]
    [Authorize(Policy = "ContributorResolver")]
    public async Task<IActionResult> UpdateIssueProgress(int workflowId, int issueId, string status)
    {
        await _issueRepository.ChangeStatus(issueId, status);
        return RedirectToAction("Index", "Issue", new { workflowId });
    }

    [HttpGet]
    [Authorize(Policy = "ContributorEditor")]
    public IActionResult EditWorkflow(int workflowId)
    {
        return RedirectToAction("Edit", "Workflow", new { id = workflowId });
    }
}
