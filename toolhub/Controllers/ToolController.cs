using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

public class ToolController : Controller
{
    private readonly IToolRepository _repository;
    private readonly IToolUpvoteRepository _upvoteRepository;

    public ToolController(IToolRepository toolRepository, IToolUpvoteRepository upvoteRepository)
    {
        _repository = toolRepository;
        _upvoteRepository = upvoteRepository;
    }

    public async Task<IActionResult> Index()
    {
        var tools = await _repository.GetAllAsync();
        return View(tools);
    }

    [Authorize]
    [HttpGet]
    public IActionResult Create()
    {
        ViewBag.Page = "Create";
        return View();
    }

    [Authorize]
    [HttpPost]
    public async Task<IActionResult> Create(string Name, string Desciption, string Url)
    {
        string? userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null)
        {
            return Unauthorized();
        }
        var newTool = new Tool
        {
            UserId = userId,
            Name = Name,
            Description = Desciption,
            Url = Url,
            CreatedAt = DateTime.UtcNow
        };
        await _repository.AddAsync(newTool);
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Search(string? term)
    {
        var tools = await _repository.SearchAsync(term);
        return PartialView("_ToolTablePartial", tools);
    }

    [Authorize]
    [HttpPost]
    public async Task<IActionResult> Delete(int id, string? returnUrl = null)
    {
        var tool = await _repository.GetByIdAsync(id);
        if (tool == null) return NotFound();

        string? currentUser = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (tool.UserId != currentUser) return Forbid();

        await _repository.DeleteToolLinks(id);
        await _repository.DeleteAsync(id);

        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl);
        }
        return Redirect("/Identity/Account/Manage");
    }

    [Authorize]
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var tool = await _repository.GetByIdAsync(id);
        if (tool == null) return NotFound();

        string? currentUser = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (tool.UserId != currentUser) return Forbid();

        ViewBag.Page = "Edit";
        return View("Create", tool);
    }

    [Authorize]
    [HttpPost]
    public async Task<IActionResult> Edit(int Id, string Name, string Desciption, string Url)
    {
        var existing = await _repository.GetByIdAsync(Id);
        if (existing == null) return NotFound();

        string? userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null || existing.UserId != userId)
        {
            return Forbid();
        }

        existing.Name = Name;
        existing.Description = Desciption;
        existing.Url = Url;

        await _repository.UpdateAsync(existing);
        return Redirect("/Identity/Account/Manage");
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var tool = await _repository.GetByIdAsync(id);
        if (tool == null) return NotFound();

        string? userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        ViewBag.UpvoteCount = await _upvoteRepository.GetToolUpvoteCount(id);
        ViewBag.HasUpvoted = userId != null && await _upvoteRepository.GetUpvote(id, userId) != null;
        return View(tool);
    }
}
