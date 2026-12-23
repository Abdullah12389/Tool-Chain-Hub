using System.Data;
using Dapper;
using toolhub.Data;

public class WorkflowRepository : GenericRepository<Workflow>, IWorkflowRepository
{
    public WorkflowRepository(IDbConnection connection) : base(connection)
    {
    }

    public async Task<int> AddWorkflowWithToolsAsync(List<int> toolIds, Workflow workflow)
    {
        if (_connection.State != ConnectionState.Open)
        {
            _connection.Open();
        }
        var properties = GetProperties();
        var columns = string.Join(", ", properties);
        var parameters = string.Join(", ", properties.Select(p => $"@{p}"));

        string insertWorkflowQuery = $@"
            INSERT INTO Workflows ({columns}) 
            VALUES ({parameters});
            SELECT CAST(SCOPE_IDENTITY() AS int);";
        string addContributer = $@"
            INSERT INTO Contributers (WorkflowId, UserId, Role) 
            VALUES (@WorkflowId,@UserId,@Role);";
        string addContributor = @"
            INSERT INTO Contributors (WorkflowId, UserId, AccessLevel, CreatedAt)
            VALUES (@WorkflowId, @UserId, @AccessLevel, @CreatedAt);";

        using IDbTransaction transaction = _connection.BeginTransaction();
        try
        {
            int workflowId = await _connection.ExecuteScalarAsync<int>(
                insertWorkflowQuery,
                workflow,
                transaction
            );
            if (toolIds != null && toolIds.Count > 0)
            {
                var linkParameters = toolIds.Select(tid => new
                {
                    WorkflowId = workflowId,
                    ToolId = tid
                });

                string createLinksQuery = @"
                    INSERT INTO ToolWorkflow (ToolId, WorkflowId) 
                    VALUES (@ToolId, @WorkflowId);";

                await _connection.ExecuteAsync(
                    createLinksQuery,
                    linkParameters,
                    transaction
                );
            }
            await _connection.ExecuteAsync(addContributer, new {WorkflowId = workflowId, UserId = workflow.UserId, Role = Role.Owner},transaction);
            await _connection.ExecuteAsync(addContributor, new { WorkflowId = workflowId, UserId = workflow.UserId, AccessLevel = (int)ContributorAccessLevel.Owner, CreatedAt = DateTime.UtcNow }, transaction);

            transaction.Commit();
            return workflowId;
        }
        catch (Exception)
        {
            transaction.Rollback();
            throw;
        }
    }

    public async Task<bool> UpdateWorkflowWithToolsAsync(List<int> toolIds, Workflow workflow)
    {
        if (_connection.State != ConnectionState.Open)
        {
            _connection.Open();
        }

        var properties = GetProperties();
        var setClause = string.Join(", ", properties.Select(p => $"{p} = @{p}"));
        string updateWorkflowQuery = $"UPDATE Workflows SET {setClause} WHERE Id = @Id;";

        string deleteOldLinksQuery = "DELETE FROM ToolWorkflow WHERE WorkflowId = @WorkflowId;";

        using IDbTransaction transaction = _connection.BeginTransaction();
        try
        {
            int rowsAffected = await _connection.ExecuteAsync(
                updateWorkflowQuery,
                workflow,
                transaction
            );
            await _connection.ExecuteAsync(
                deleteOldLinksQuery,
                new { WorkflowId = workflow.Id },
                transaction
            );
            if (toolIds != null && toolIds.Count > 0)
            {
                var linkParameters = toolIds.Select(tid => new
                {
                    WorkflowId = workflow.Id,
                    ToolId = tid
                });

                string createLinksQuery = @"
                    INSERT INTO ToolWorkflow (ToolId, WorkflowId) 
                    VALUES (@ToolId, @WorkflowId);";

                await _connection.ExecuteAsync(
                    createLinksQuery,
                    linkParameters,
                    transaction
                );
            }

            transaction.Commit();
            return rowsAffected > 0;
        }
        catch (Exception)
        {
            transaction.Rollback();
            throw;
        }
    }

    public async Task<IEnumerable<Workflow>> SearchAsync(string? term)
    {
        if (string.IsNullOrWhiteSpace(term))
            return await GetAllAsync();

        string query = @"
            SELECT * FROM Workflows 
            WHERE Title LIKE @Term OR Description LIKE @Term";

        return await _connection.QueryAsync<Workflow>(query, new { Term = $"%{term.Trim()}%" });
    }

    public async Task<IEnumerable<Workflow>> GetPublicAsync()
    {
        string query = "SELECT * FROM Workflows WHERE Visibility = @Visibility ORDER BY Id DESC";
        return await _connection.QueryAsync<Workflow>(query, new { Visibility = (int)Visibility.PUBLIC });
    }

    public async Task<IEnumerable<Workflow>> SearchPublicAsync(string? term)
    {
        if (string.IsNullOrWhiteSpace(term))
            return await GetPublicAsync();

        string query = @"
            SELECT * FROM Workflows 
            WHERE Visibility = @Visibility AND (Title LIKE @Term OR Description LIKE @Term)
            ORDER BY Id DESC";

        return await _connection.QueryAsync<Workflow>(query, new { Visibility = (int)Visibility.PUBLIC, Term = $"%{term.Trim()}%" });
    }

    public async Task<IEnumerable<Workflow>> GetByUserIdAsync(string userId, string? term = null)
    {
        if (string.IsNullOrWhiteSpace(term))
        {
            string query = "SELECT * FROM Workflows WHERE UserId = @UserId ORDER BY Id DESC";
            return await _connection.QueryAsync<Workflow>(query, new { UserId = userId });
        }

        string searchQuery = @"
            SELECT * FROM Workflows 
            WHERE UserId = @UserId AND (Title LIKE @Term OR Description LIKE @Term)
            ORDER BY Id DESC";
        return await _connection.QueryAsync<Workflow>(searchQuery, new { UserId = userId, Term = $"%{term.Trim()}%" });
    }

    public async Task<int> GetPublicCountAsync()
    {
        string query = "SELECT COUNT(*) FROM Workflows WHERE Visibility = @Visibility";
        return await _connection.ExecuteScalarAsync<int>(query, new { Visibility = (int)Visibility.PUBLIC });
    }

    public async Task<int> GetCountAsync()
    {
        return await _connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM Workflows");
    }

    public async Task<int> GetUnverifiedCountAsync()
    {
        return await _connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM Workflows WHERE IsVerified = 0");
    }

    public async Task<int> GetContributorCountAsync()
    {
        string query = @"
            SELECT COUNT(DISTINCT UserId) FROM (
                SELECT UserId FROM Workflows
                UNION
                SELECT UserId FROM Tools
            ) AS Contributors";
        return await _connection.ExecuteScalarAsync<int>(query);
    }

    public async Task<IEnumerable<Workflow>> GetPublicPagedAsync(int offset, int limit = 50)
    {
        const string query = """
            SELECT * FROM Workflows
            WHERE Visibility = @Visibility
            ORDER BY CreatedAt DESC, Id DESC
            OFFSET @Offset ROWS FETCH NEXT @Limit ROWS ONLY
            """;
        return await _connection.QueryAsync<Workflow>(query, new
        {
            Visibility = (int)Visibility.PUBLIC,
            Offset = offset,
            Limit = limit
        });
    }

    public async Task<bool> DeleteWorkflowlinks(int workflowId)
    {
        if (_connection.State != ConnectionState.Open)
        {
            _connection.Open();
        }
        string toolLinkDelete = "DELETE FROM ToolWorkflow WHERE WorkflowId = @WorkflowId";
        string upvoteDelete = "DELETE FROM WorkflowUpvotes WHERE WorkflowId = @WorkflowId";
        string issueDelete = "DELETE FROM Issues WHERE WorkflowId = @WorkflowId";
        string contributerDelete = "DELETE FROM Contributers WHERE WorkflowId = @WorkflowId";
        string contributorsDelete = "DELETE FROM Contributors WHERE WorkflowId = @WorkflowId";
        string workflowDelete = "DELETE FROM Workflows WHERE Id = @WorkflowId";

        using IDbTransaction transaction = _connection.BeginTransaction();
        try
        {
            await _connection.ExecuteAsync(toolLinkDelete, new { WorkflowId = workflowId }, transaction);
            await _connection.ExecuteAsync(upvoteDelete, new { WorkflowId = workflowId }, transaction);
            await _connection.ExecuteAsync(issueDelete, new { WorkflowId = workflowId }, transaction);
            await _connection.ExecuteAsync(contributerDelete, new { WorkflowId = workflowId }, transaction);
            await _connection.ExecuteAsync(contributorsDelete, new { WorkflowId = workflowId }, transaction);
            int rows = await _connection.ExecuteAsync(workflowDelete, new { WorkflowId = workflowId }, transaction);
            transaction.Commit();
            return rows > 0;
        }
        catch (Exception)
        {
            transaction.Rollback();
            throw;
        }
    }
}
