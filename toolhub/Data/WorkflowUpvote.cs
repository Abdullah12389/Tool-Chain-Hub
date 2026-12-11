using Microsoft.EntityFrameworkCore;
using toolhub.Data;

[Index(nameof(UserId),nameof(WorkflowId),IsUnique = true)]
public class WorkflowUpvote
{
    public int Id{get;set;}
    public required string UserId{get;set;} = string.Empty;
    public required int WorkflowId{get;set;}
    public ApplicationUser? User{get;set;}
    public Workflow Workflow{get;set;} = null!;
}