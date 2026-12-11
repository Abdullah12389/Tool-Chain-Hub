using Microsoft.EntityFrameworkCore;
using toolhub.Data;
public enum Status
{
    INITIATED,
    INPROGRESS,
    RESOLVED,
}
[Index(nameof(UserId),nameof(WorkflowId), IsUnique = false)]
public class Issue
{
    public int Id{get;set;}
    public string Title{get;set;} = string.Empty;
    public string Desciption{get;set;} = string.Empty;
    public required string  UserId {get;set;}
    public int WorkflowId{get;set;}
    public Status Status {get;set;} = Status.INITIATED;
    public Workflow Workflow {get;set;} = null!;
    public DateTime CreatedAt {get;set;} = DateTime.UtcNow;
    public DateTime? StartedAt {get;set;}
    public DateTime? ResolvedAt {get;set;}
    public ApplicationUser User{get;set;} = null!;
}