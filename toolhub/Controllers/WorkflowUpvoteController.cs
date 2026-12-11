using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

[Authorize]
public class WorkflowUpvoteController : Controller
{
    private readonly IWorkflowUpvoteRepository _upvoteRepository;

    public WorkflowUpvoteController(IWorkflowUpvoteRepository upvoteRepository)
    {
        _upvoteRepository = upvoteRepository;
    }

    [HttpPost]
    public async Task<IActionResult> Toggle(int WorkflowId)
    {
        string? userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null) return Unauthorized();

        var upvote = await _upvoteRepository.GetUpvote(WorkflowId,userId);
        bool upvoted;
        int count = await _upvoteRepository.GetWorkflowUpvoteCount(WorkflowId);

        if (upvote != null)
        {
            await _upvoteRepository.DeleteAsync(upvote.Id);
            upvoted = false;
            count -= 1;
        }
        else
        {
            await _upvoteRepository.AddAsync(new WorkflowUpvote
            {
                WorkflowId = WorkflowId,
                UserId = userId
            });
            upvoted = true;
            count += 1;
        }

        return Json(new { upvoted, count });
    }
}