using System.Data;
using Dapper;

public class ToolUpvoteRepostiory : GenericRepository<ToolUpvote>, IToolUpvoteRepository
{
    public ToolUpvoteRepostiory(IDbConnection connection) : base(connection)
    {
    }

    public async Task<ToolUpvote?> GetUpvote(int toolId, string userId)
    {
        string query = "SELECT * FROM ToolUpvotes WHERE ToolId = @tid AND UserId = @uid";
        return await _connection.QueryFirstOrDefaultAsync<ToolUpvote>(query, new { tid = toolId, uid = userId });
    }

    public async Task<int> GetToolUpvoteCount(int toolId)
    {
        string query = "SELECT COUNT(Id) FROM ToolUpvotes WHERE ToolId = @tid";
        return await _connection.QuerySingleAsync<int>(query, new { tid = toolId });
    }

    public async Task<int> GetUpvotesGivenCountAsync(string userId)
    {
        string query = "SELECT COUNT(Id) FROM ToolUpvotes WHERE UserId = @uid";
        return await _connection.ExecuteScalarAsync<int>(query, new { uid = userId });
    }

    public async Task<int> GetUpvotesReceivedCountAsync(string userId)
    {
        string query = @"
            SELECT COUNT(tu.Id)
            FROM ToolUpvotes tu
            INNER JOIN Tools t ON t.Id = tu.ToolId
            WHERE t.UserId = @uid";
        return await _connection.ExecuteScalarAsync<int>(query, new { uid = userId });
    }
}
