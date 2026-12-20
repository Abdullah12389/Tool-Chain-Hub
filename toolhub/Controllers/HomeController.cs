using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using toolhub.Models;

namespace toolhub.Controllers;

public class HomeController : Controller
{
    private readonly IToolRepository _toolRepository;
    private readonly IWorkflowRepository _workflowRepository;

    public HomeController(IToolRepository toolRepository, IWorkflowRepository workflowRepository)
    {
        _toolRepository = toolRepository;
        _workflowRepository = workflowRepository;
    }

    public async Task<IActionResult> Index()
    {
        var allTools = await _toolRepository.GetAllAsync();
        var publicWorkflows = await _workflowRepository.GetPublicAsync();

        var stats = new HomeStatsViewModel
        {
            TotalTools = await _toolRepository.GetCountAsync(),
            TotalPublicWorkflows = await _workflowRepository.GetPublicCountAsync(),
            TotalContributors = await _workflowRepository.GetContributorCountAsync(),
            FeaturedTools = allTools
                .OrderByDescending(t => t.IsVerified)
                .ThenByDescending(t => t.CreatedAt)
                .Take(4)
                .ToList(),
            FeaturedWorkflows = publicWorkflows
                .OrderByDescending(w => w.IsVerified)
                .ThenByDescending(w => w.CreatedAt)
                .Take(6)
                .ToList()
        };

        return View(stats);
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
