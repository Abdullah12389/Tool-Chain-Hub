using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using toolhub.Data;

[Authorize]
public class ToolUpvoteController : Controller
{
    private readonly IToolUpvoteRepository _upvoteRepository;

    public ToolUpvoteController(IToolUpvoteRepository upvoteRepository)
    {
        _upvoteRepository = upvoteRepository;
    }

    [HttpPost]
    public async Task<IActionResult> Toggle(int toolId)
    {
        string? userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null) return Unauthorized();

        var upvote = await _upvoteRepository.GetUpvote(toolId,userId);
        bool upvoted;
        int count = await _upvoteRepository.GetToolUpvoteCount(toolId);

        if (upvote != null)
        {
            await _upvoteRepository.DeleteAsync(upvote.Id);
            upvoted = false;
            count -= 1;
        }
        else
        {
            await _upvoteRepository.AddAsync(new ToolUpvote
            {
                ToolId = toolId,
                UserId = userId
            });
            upvoted = true;
            count += 1;
        }

        return Json(new { upvoted, count });
    }
}