using System.Data;
using Dapper;

public class WorkflowUpvoteRepository : GenericRepository<WorkflowUpvote>, IWorkflowUpvoteRepository
{
    public WorkflowUpvoteRepository(IDbConnection connection) : base(connection)
    {
    }

    public async Task<WorkflowUpvote?> GetUpvote(int workflowId, string userId)
    {
        string query = "SELECT * FROM WorkflowUpvotes WHERE WorkflowId = @wid AND UserId = @uid";
        return await _connection.QueryFirstOrDefaultAsync<WorkflowUpvote>(query, new { wid = workflowId, uid = userId });
    }

    public async Task<int> GetWorkflowUpvoteCount(int workflowId)
    {
        string query = "SELECT COUNT(Id) FROM WorkflowUpvotes WHERE WorkflowId = @wid";
        return await _connection.QuerySingleAsync<int>(query, new { wid = workflowId });
    }

    public async Task<int> GetUpvotesGivenCountAsync(string userId)
    {
        string query = "SELECT COUNT(Id) FROM WorkflowUpvotes WHERE UserId = @uid";
        return await _connection.ExecuteScalarAsync<int>(query, new { uid = userId });
    }

    public async Task<int> GetUpvotesReceivedCountAsync(string userId)
    {
        string query = @"
            SELECT COUNT(wu.Id)
            FROM WorkflowUpvotes wu
            INNER JOIN Workflows w ON w.Id = wu.WorkflowId
            WHERE w.UserId = @uid";
        return await _connection.ExecuteScalarAsync<int>(query, new { uid = userId });
    }
}
