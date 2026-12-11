public interface IWorkflowUpvoteRepository : IGenericRepository<WorkflowUpvote>
{
    Task<WorkflowUpvote?> GetUpvote(int workflowId, string userId);
    Task<int> GetWorkflowUpvoteCount(int workflowId);
    Task<int> GetUpvotesGivenCountAsync(string userId);
    Task<int> GetUpvotesReceivedCountAsync(string userId);
}
