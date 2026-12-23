using System.Data;
using Dapper;
using toolhub.Areas.Admin.Models;

public class UserRepository : GenericRepository<ApplicationUser>, IUserRepository
{
    public UserRepository(IDbConnection connection) : base(connection)
    {
    }

    public Task<int> GetCountAsync(string? term = null)
    {
        string? likeTerm = string.IsNullOrWhiteSpace(term) ? null : $"%{term.Trim()}%";
        const string sql = """
            SELECT COUNT(*)
            FROM AspNetUsers
            WHERE (@Term IS NULL OR Email LIKE @Term OR UserName LIKE @Term)
            """;
        return _connection.ExecuteScalarAsync<int>(sql, new { Term = likeTerm });
    }

    public async Task<List<AdminUserViewModel>> GetPagedAsync(int offset, int limit = 50, string? term = null)
    {
        string? likeTerm = string.IsNullOrWhiteSpace(term) ? null : $"%{term.Trim()}%";
        const string sql = """
            SELECT u.Id,
                   COALESCE(u.Email, '') AS Email,
                   COALESCE(u.UserName, '') AS UserName,
                   COALESCE(MIN(r.Name), 'User') AS Role,
                   u.EmailConfirmed
            FROM AspNetUsers u
            LEFT JOIN AspNetUserRoles ur ON ur.UserId = u.Id
            LEFT JOIN AspNetRoles r ON r.Id = ur.RoleId
            WHERE (@Term IS NULL OR u.Email LIKE @Term OR u.UserName LIKE @Term)
            GROUP BY u.Id, u.Email, u.UserName, u.EmailConfirmed
            ORDER BY u.Email ASC, u.Id ASC
            OFFSET @Offset ROWS FETCH NEXT @Limit ROWS ONLY
            """;
        var rows = await _connection.QueryAsync<AdminUserViewModel>(sql, new
        {
            Term = likeTerm,
            Offset = offset,
            Limit = limit
        });
        return rows.ToList();
    }
}
