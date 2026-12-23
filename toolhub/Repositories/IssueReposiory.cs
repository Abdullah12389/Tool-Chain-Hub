using System.Data;
using Dapper;

public class IssueReposiory : GenericRepository<Issue>, IIssueRepository
{
    public IssueReposiory(IDbConnection connection) : base(connection)
    {
    }

    public async Task<IEnumerable<IssueViewModel>> GetByWorkflowIdAsync(int workflowId)
    {
        string query = """
            SELECT i.*, u.UserName
            FROM Issues i
            LEFT JOIN AspNetUsers u ON u.Id = i.UserId 
            WHERE i.WorkflowId = @WorkflowId
            ORDER BY i.CreatedAt DESC
            """;
        return await _connection.QueryAsync<IssueViewModel>(query, new { WorkflowId = workflowId });
    }

    public async Task<IEnumerable<IssueViewModel>> GetByWorkflowIdPagedAsync(int workflowId, int offset, int limit = 50)
    {
        const string query = """
            SELECT i.*, u.UserName
            FROM Issues i
            LEFT JOIN AspNetUsers u ON u.Id = i.UserId
            WHERE i.WorkflowId = @WorkflowId
            ORDER BY i.CreatedAt DESC, i.Id DESC
            OFFSET @Offset ROWS FETCH NEXT @Limit ROWS ONLY
            """;
        return await _connection.QueryAsync<IssueViewModel>(query, new { WorkflowId = workflowId, Offset = offset, Limit = limit });
    }

    public async Task<int> GetCountByWorkflowIdAsync(int workflowId)
    {
        const string query = "SELECT COUNT(*) FROM Issues WHERE WorkflowId = @WorkflowId";
        return await _connection.ExecuteScalarAsync<int>(query, new { WorkflowId = workflowId });
    }

    public async Task<int> GetCountAsync()
    {
        return await _connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM Issues");
    }

    public async Task<IEnumerable<IssueViewModel>> GetByUserIdAsync(string userId, string? term = null)
    {
        if (string.IsNullOrWhiteSpace(term))
        {
            string query = """
                SELECT i.*, u.UserName
                FROM Issues i
                LEFT JOIN AspNetUsers u ON u.Id = i.UserId
                WHERE i.UserId = @UserId
                ORDER BY i.CreatedAt DESC
                """;
            return await _connection.QueryAsync<IssueViewModel>(query, new { UserId = userId });
        }

        string searchQuery = """
            SELECT i.*, u.UserName
            FROM Issues i
            LEFT JOIN AspNetUsers u ON u.Id = i.UserId
            WHERE i.UserId = @UserId AND (i.Title LIKE @Term OR i.Desciption LIKE @Term OR CAST(i.Id AS NVARCHAR(20)) LIKE @Term)
            ORDER BY i.CreatedAt DESC
            """;
        return await _connection.QueryAsync<IssueViewModel>(searchQuery, new { UserId = userId, Term = $"%{term.Trim()}%" });
    }

    public async Task<bool> ChangeStatus(int issueId, string status)
    {
        var dict = new Dictionary<string, Status>(StringComparer.OrdinalIgnoreCase)
        {
            { "Initiated", Status.INITIATED },
            { "InProgress", Status.INPROGRESS },
            { "Resolved", Status.RESOLVED }
        };

        if (!dict.TryGetValue(status, out var targetStatus))
        {
            return false;
        }

        var existing = await GetByIdAsync(issueId);
        if (existing == null)
        {
            return false;
        }

        if (existing.Status == Status.INITIATED && targetStatus == Status.INPROGRESS)
        {
            string query = "UPDATE Issues SET Status = @NewStatus, StartedAt = @Now WHERE Id = @IssueId";
            int rows = await _connection.ExecuteAsync(query, new { NewStatus = (int)targetStatus, Now = DateTime.UtcNow, IssueId = issueId });
            return rows > 0;
        }

        if (existing.Status == Status.INPROGRESS && targetStatus == Status.RESOLVED)
        {
            string query = "UPDATE Issues SET Status = @NewStatus, ResolvedAt = @Now WHERE Id = @IssueId";
            int rows = await _connection.ExecuteAsync(query, new { NewStatus = (int)targetStatus, Now = DateTime.UtcNow, IssueId = issueId });
            return rows > 0;
        }

        return false;
    }
}
