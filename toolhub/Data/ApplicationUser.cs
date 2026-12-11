using Microsoft.AspNetCore.Identity;

public class ApplicationUser : IdentityUser
{
    public string? Bio { get; set; }
    public string? GithubProfileUrl { get; set; }
}