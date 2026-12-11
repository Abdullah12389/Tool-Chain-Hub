using System.ComponentModel.DataAnnotations;

namespace toolhub.Data;

public class Notification
{
    public int Id { get; set; }
    [Required]
    public string Content { get; set; } = string.Empty;
    [Required]
    public string UserId { get; set; } = string.Empty;
    public bool IsRead { get; set; } = false;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public ApplicationUser User { get; set; } = null!;
}
