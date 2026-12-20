namespace toolhub.Areas.Admin.Models;

public class AdminUserViewModel
{
    public string Id { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public string Role { get; set; } = "User";
    public bool EmailConfirmed { get; set; }
}
