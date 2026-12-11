using toolhub.Data;

public interface INotificationRepository : IGenericRepository<Notification>
{
    Task<IEnumerable<Notification>> GetByUserIdAsync(string userId);
    Task<int> GetUnreadCountAsync(string userId);
    Task<bool> MarkAsReadAsync(int id, string userId);
    Task<bool> MarkAsUnreadAsync(int id, string userId);
    Task<bool> MarkAllAsReadAsync(string userId);
}
