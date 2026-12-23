using toolhub.Data;

public interface IWorkflowRepository : IGenericRepository<Workflow>
{
    Task<int> AddWorkflowWithToolsAsync(List<int> toolIds, Workflow workflow);
    Task<bool> DeleteWorkflowlinks(int workflowId);
    Task<IEnumerable<Workflow>> SearchAsync(string? term);
    Task<IEnumerable<Workflow>> GetPublicAsync();
    Task<IEnumerable<Workflow>> SearchPublicAsync(string? term);
    Task<IEnumerable<Workflow>> GetByUserIdAsync(string userId, string? term = null);
    Task<int> GetPublicCountAsync();
    Task<int> GetCountAsync();
    Task<int> GetUnverifiedCountAsync();
    Task<int> GetContributorCountAsync();  
    Task<bool> UpdateWorkflowWithToolsAsync(List<int> toolIds, Workflow workflow);
    Task<IEnumerable<Workflow>> GetPublicPagedAsync(int offset, int limit = 50);
}
