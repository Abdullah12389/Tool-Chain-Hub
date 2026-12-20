using toolhub.Data;

namespace toolhub.Models;

public class HomeStatsViewModel
{
    public int TotalTools { get; set; }
    public int TotalPublicWorkflows { get; set; }
    public int TotalContributors { get; set; }
    public IEnumerable<Tool> FeaturedTools { get; set; } = Enumerable.Empty<Tool>();
    public IEnumerable<Workflow> FeaturedWorkflows { get; set; } = Enumerable.Empty<Workflow>();
}
