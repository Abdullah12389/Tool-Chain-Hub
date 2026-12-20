public interface IToolRepository : IGenericRepository<Tool>
{
    Task<bool> DeleteToolLinks(int toolId);
    Task<IEnumerable<Tool>> SearchAsync(string? term);
    Task<IEnumerable<Tool>> GetByUserIdAsync(string userId, string? term = null);
    Task<int> GetCountAsync();
    Task<IEnumerable<Tool>> GetPagedAsync(int offset, int limit = 50);
}
