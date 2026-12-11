using Microsoft.EntityFrameworkCore;
namespace toolhub.Data;
public enum Visibility
{
    PRIVATE,
    PUBLIC
}


[PrimaryKey(nameof(Id))]
public class Workflow
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public bool IsVerified { get; set; } = false;
    public required string UserId { get; set; }
    public Visibility Visibility { get; set; } = Visibility.PRIVATE;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public string GraphJson{get;set;} = string.Empty;
    public ApplicationUser User { get; set; } = null!;
}