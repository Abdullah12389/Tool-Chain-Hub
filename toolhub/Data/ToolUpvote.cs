using Microsoft.EntityFrameworkCore;

[Index(nameof(UserId),nameof(ToolId), IsUnique = true)]
public class ToolUpvote
{
    public int Id{get;set;}
    public required string UserId{get;set;} = string.Empty;
    public required int ToolId{get;set;}
    public ApplicationUser User{get;set;} = null!;
    public Tool Tool{get;set;} = null!;
}