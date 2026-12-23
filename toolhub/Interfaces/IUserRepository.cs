using toolhub.Areas.Admin.Models;

public interface IUserRepository : IGenericRepository<ApplicationUser>
{
    Task<int> GetCountAsync(string? term = null);
    Task<List<AdminUserViewModel>> GetPagedAsync(int offset, int limit = 50, string? term = null);
}
