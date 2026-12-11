public interface IToolUpvoteRepository : IGenericRepository<ToolUpvote>
{
    Task<ToolUpvote?> GetUpvote(int toolId, string userId);
    Task<int> GetToolUpvoteCount(int toolId);
    Task<int> GetUpvotesGivenCountAsync(string userId);
    Task<int> GetUpvotesReceivedCountAsync(string userId);
}
