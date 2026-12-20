using System.Data;
using Dapper;
using toolhub.Data;

public class ContributorsRepository : IContributorsRepository
{
    private readonly IDbConnection _connection;

    public ContributorsRepository(IDbConnection connection)
    {
        _connection = connection;
    }

    public async Task<IEnumerable<ContributorViewModel>> GetByWorkflowIdAsync(int workflowId)
    {
        const string sql = """
            SELECT c.Id, c.WorkflowId, c.UserId, u.UserName, u.Email, c.AccessLevel, c.CreatedAt
            FROM Contributors c
            INNER JOIN AspNetUsers u ON u.Id = c.UserId
            WHERE c.WorkflowId = @WorkflowId
            ORDER BY c.CreatedAt DESC, c.Id DESC
            """;
        return await _connection.QueryAsync<ContributorViewModel>(sql, new { WorkflowId = workflowId });
    }

    public async Task<Contributors?> GetByUserAndWorkflowAsync(string userId, int workflowId)
    {
        const string sql = """
            SELECT Id, WorkflowId, UserId, AccessLevel, CreatedAt
            FROM Contributors
            WHERE UserId = @UserId AND WorkflowId = @WorkflowId
            """;
        return await _connection.QueryFirstOrDefaultAsync<Contributors>(sql, new { UserId = userId, WorkflowId = workflowId });
    }

    public async Task<bool> AddOrUpdateAsync(int workflowId, string userId, ContributorAccessLevel accessLevel)
    {
        var existing = await GetByUserAndWorkflowAsync(userId, workflowId);
        if (existing != null)
        {
            const string updateSql = """
                UPDATE Contributors
                SET AccessLevel = @AccessLevel
                WHERE WorkflowId = @WorkflowId AND UserId = @UserId
                """;
            int updated = await _connection.ExecuteAsync(updateSql, new
            {
                AccessLevel = (int)accessLevel,
                WorkflowId = workflowId,
                UserId = userId
            });
            return updated > 0;
        }

        const string insertSql = """
            INSERT INTO Contributors (WorkflowId, UserId, AccessLevel, CreatedAt)
            VALUES (@WorkflowId, @UserId, @AccessLevel, @CreatedAt)
            """;
        int inserted = await _connection.ExecuteAsync(insertSql, new
        {
            WorkflowId = workflowId,
            UserId = userId,
            AccessLevel = (int)accessLevel,
            CreatedAt = DateTime.UtcNow
        });
        return inserted > 0;
    }

    public async Task<bool> RemoveAsync(int workflowId, string userId)
    {
        const string sql = "DELETE FROM Contributors WHERE WorkflowId = @WorkflowId AND UserId = @UserId";
        int rows = await _connection.ExecuteAsync(sql, new { WorkflowId = workflowId, UserId = userId });
        return rows > 0;
    }
}
