using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using toolhub.Services;

public class ToolController : Controller
{
    private const int PageSize = 50;
    private readonly IToolRepository _repository;
    private readonly IToolUpvoteRepository _upvoteRepository;
    private readonly CacheKeyHelper _cacheHelper;

    public ToolController(
        IToolRepository toolRepository,
        IToolUpvoteRepository upvoteRepository,
        CacheKeyHelper cacheHelper)
    {
        _repository = toolRepository;
        _upvoteRepository = upvoteRepository;
        _cacheHelper = cacheHelper;
    }

    public async Task<IActionResult> Index(int page = 0)
    {
        if (page < 0) page = 0;
        var tools = await _cacheHelper.GetOrSetAsync(
            _cacheHelper.ToolsPageKey(page),
            () => _repository.GetPagedAsync(page * PageSize, PageSize));

        ViewBag.Page = page;
        ViewBag.PageSize = PageSize;
        ViewBag.TotalCount = await _repository.GetCountAsync();
        return View(tools);
    }

    [HttpGet]
    public async Task<IActionResult> Page(int page = 0)
    {
        if (page < 0) page = 0;
        var tools = await _cacheHelper.GetOrSetAsync(
            _cacheHelper.ToolsPageKey(page),
            () => _repository.GetPagedAsync(page * PageSize, PageSize));

        ViewBag.Page = page;
        ViewBag.PageSize = PageSize;
        ViewBag.TotalCount = await _repository.GetCountAsync();
        return PartialView("_ToolTablePartial", tools);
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
            IsVerified = User.IsInRole("Collaborator"),
            CreatedAt = DateTime.UtcNow
        };
        await _repository.AddAsync(newTool);
        await _cacheHelper.InvalidateToolsAsync();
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
        await _cacheHelper.InvalidateToolsAsync();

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
        await _cacheHelper.InvalidateToolsAsync();
        return Redirect("/Identity/Account/Manage");
    }

    [HttpGet]
    [ResponseCache(Duration = 1200, Location = ResponseCacheLocation.Client, VaryByQueryKeys = new[] { "id" })]
    public async Task<IActionResult> Details(int id)
    {
        var tool = await _repository.GetByIdAsync(id);
        if (tool == null) return NotFound();

        string? userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        ViewBag.UpvoteCount = await _upvoteRepository.GetToolUpvoteCount(id);
        ViewBag.HasUpvoted = userId != null && await _upvoteRepository.GetUpvote(id, userId) != null;
        ViewBag.CanEdit = userId != null && tool.UserId == userId;
        return View(tool);
    }
}
