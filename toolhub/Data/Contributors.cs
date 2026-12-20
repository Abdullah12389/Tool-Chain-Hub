using Microsoft.EntityFrameworkCore;

namespace toolhub.Data;

public enum ContributorAccessLevel
{
    Resolver = 0,
    Owner = 1,
    Editor = 2
}

[Index(nameof(UserId), nameof(WorkflowId), IsUnique = true)]
public class Contributors
{
    public int Id { get; set; }
    public int WorkflowId { get; set; }
    public required string UserId { get; set; }
    public ContributorAccessLevel AccessLevel { get; set; } = ContributorAccessLevel.Resolver;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ApplicationUser User { get; set; } = null!;
    public Workflow Workflow { get; set; } = null!;
}
