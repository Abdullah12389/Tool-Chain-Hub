public interface IIssueRepository : IGenericRepository<Issue>
{
    Task<IEnumerable<IssueViewModel>> GetByWorkflowIdAsync(int workflowId);
    Task<IEnumerable<IssueViewModel>> GetByWorkflowIdPagedAsync(int workflowId, int offset, int limit = 50);
    Task<int> GetCountByWorkflowIdAsync(int workflowId);
    Task<int> GetCountAsync();
    Task<IEnumerable<IssueViewModel>> GetByUserIdAsync(string userId, string? term = null);
    Task<bool> ChangeStatus(int issueId, string status);
}
