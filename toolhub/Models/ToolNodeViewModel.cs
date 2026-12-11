public class ToolNodeViewModel
{
    public int ToolId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public bool IsVerified { get; set; } = false;
    public bool IsViewOnly { get; set; } = false;
    public bool IsStartNode { get; set; } = false;
}