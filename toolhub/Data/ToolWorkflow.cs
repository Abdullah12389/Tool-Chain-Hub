using toolhub.Data;
public class ToolWorkflow
{
    public int Id { get; set; } 
    public int ToolId { get; set; }
    public Tool Tool { get; set; } = null!;
    public int WorkflowId { get; set; }
    public Workflow Workflow { get; set; } = null!;
}