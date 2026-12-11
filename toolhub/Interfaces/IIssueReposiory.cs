public interface IIssueRepository : IGenericRepository<Issue>
{
    Task<IEnumerable<IssueViewModel>> GetByWorkflowIdAsync(int workflowId);
    Task<IEnumerable<IssueViewModel>> GetByUserIdAsync(string userId, string? term = null);
    Task<bool> ChangeStatus(int issueId, string status);
}
