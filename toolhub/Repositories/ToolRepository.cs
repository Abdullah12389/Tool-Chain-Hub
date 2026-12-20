using System.Data;
using Dapper;

public class ToolRepository : GenericRepository<Tool>, IToolRepository
{
    public ToolRepository(IDbConnection connection) : base(connection)
    {
    }

    public async Task<bool> DeleteToolLinks(int toolId)
    {
        if (_connection.State != ConnectionState.Open)
        {
            _connection.Open();
        }
        string deleteLinks = "DELETE FROM ToolWorkflow WHERE ToolId = @ToolId";
        string deleteUpvotes = "DELETE FROM ToolUpvotes WHERE ToolId = @ToolId";
        int rowsAffected = await _connection.ExecuteAsync(deleteLinks, new { ToolId = toolId });
        rowsAffected += await _connection.ExecuteAsync(deleteUpvotes, new { ToolId = toolId });
        return rowsAffected > 0;
    }

    public async Task<IEnumerable<Tool>> SearchAsync(string? term)
    {
        if (string.IsNullOrWhiteSpace(term))
            return await GetAllAsync();

        string query = @"
            SELECT * FROM Tools 
            WHERE Name LIKE @Term OR Description LIKE @Term";

        return await _connection.QueryAsync<Tool>(query, new { Term = $"%{term.Trim()}%" });
    }

    public async Task<IEnumerable<Tool>> GetByUserIdAsync(string userId, string? term = null)
    {
        if (string.IsNullOrWhiteSpace(term))
        {
            string query = "SELECT * FROM Tools WHERE UserId = @UserId ORDER BY Id DESC";
            return await _connection.QueryAsync<Tool>(query, new { UserId = userId });
        }

        string searchQuery = @"
            SELECT * FROM Tools 
            WHERE UserId = @UserId AND (Name LIKE @Term OR Description LIKE @Term)
            ORDER BY Id DESC";
        return await _connection.QueryAsync<Tool>(searchQuery, new { UserId = userId, Term = $"%{term.Trim()}%" });
    }

    public async Task<int> GetCountAsync()
    {
        string query = "SELECT COUNT(Id) FROM Tools";
        return await _connection.ExecuteScalarAsync<int>(query);
    }

    public async Task<IEnumerable<Tool>> GetPagedAsync(int offset, int limit = 50)
    {
        const string query = """
            SELECT * FROM Tools
            ORDER BY CreatedAt DESC, Id DESC
            OFFSET @Offset ROWS FETCH NEXT @Limit ROWS ONLY
            """;
        return await _connection.QueryAsync<Tool>(query, new { Offset = offset, Limit = limit });
    }
}
