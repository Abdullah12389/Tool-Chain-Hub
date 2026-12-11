using Microsoft.EntityFrameworkCore;
using toolhub.Data;

public enum Role
{
    Owner,
    Contributer
}

[Index(nameof(UserId),nameof(WorkflowId),IsUnique = true)]
public class Contributer
{
    public int Id{get;set;}
    public int WorkflowId{get;set;}
    public required string UserId{get;set;}
    public Role Role{get;set;}
    public ApplicationUser User{get;set;} = null!;
    public Workflow Workflow{get;set;} = null!;
}