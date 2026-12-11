public class IssueViewModel
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Desciption { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public int WorkflowId { get; set; }
    public Status Status { get; set; } = Status.INITIATED;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? StartedAt { get; set; }
    public DateTime? ResolvedAt { get; set; }
}
