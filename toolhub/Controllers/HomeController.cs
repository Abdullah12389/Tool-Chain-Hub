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
        var stats = new HomeStatsViewModel
        {
            TotalTools = await _toolRepository.GetCountAsync(),
            TotalPublicWorkflows = await _workflowRepository.GetPublicCountAsync(),
            TotalContributors = await _workflowRepository.GetContributorCountAsync()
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
