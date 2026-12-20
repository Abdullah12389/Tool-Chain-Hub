using toolhub.Data;

public interface IContributorsRepository
{
    Task<IEnumerable<ContributorViewModel>> GetByWorkflowIdAsync(int workflowId);
    Task<Contributors?> GetByUserAndWorkflowAsync(string userId, int workflowId);
    Task<bool> AddOrUpdateAsync(int workflowId, string userId, ContributorAccessLevel accessLevel);
    Task<bool> RemoveAsync(int workflowId, string userId);
}

public class ContributorViewModel
{
    public int Id { get; set; }
    public int WorkflowId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string? UserName { get; set; }
    public string? Email { get; set; }
    public ContributorAccessLevel AccessLevel { get; set; }
    public DateTime CreatedAt { get; set; }
}
