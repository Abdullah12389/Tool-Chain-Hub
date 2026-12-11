using System.Data;
using Dapper;
using toolhub.Data;

public class NotificationRepository : GenericRepository<Notification>, INotificationRepository
{
    public NotificationRepository(IDbConnection connection) : base(connection)
    {
    }

    public async Task<IEnumerable<Notification>> GetByUserIdAsync(string userId)
    {
        string query = "SELECT * FROM Notifications WHERE UserId = @UserId ORDER BY CreatedAt DESC, Id DESC";
        return await _connection.QueryAsync<Notification>(query, new { UserId = userId });
    }

    public async Task<int> GetUnreadCountAsync(string userId)
    {
        string query = "SELECT COUNT(Id) FROM Notifications WHERE UserId = @UserId AND IsRead = 0";
        return await _connection.ExecuteScalarAsync<int>(query, new { UserId = userId });
    }

    public async Task<bool> MarkAsReadAsync(int id, string userId)
    {
        string query = "UPDATE Notifications SET IsRead = 1 WHERE Id = @Id AND UserId = @UserId";
        int rows = await _connection.ExecuteAsync(query, new { Id = id, UserId = userId });
        return rows > 0;
    }

    public async Task<bool> MarkAsUnreadAsync(int id, string userId)
    {
        string query = "UPDATE Notifications SET IsRead = 0 WHERE Id = @Id AND UserId = @UserId";
        int rows = await _connection.ExecuteAsync(query, new { Id = id, UserId = userId });
        return rows > 0;
    }

    public async Task<bool> MarkAllAsReadAsync(string userId)
    {
        string query = "UPDATE Notifications SET IsRead = 1 WHERE UserId = @UserId AND IsRead = 0";
        int rows = await _connection.ExecuteAsync(query, new { UserId = userId });
        return rows > 0;
    }
}
