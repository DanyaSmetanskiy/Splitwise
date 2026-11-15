namespace Splitwise.DAL.Entities;

// Повернення боргу: FromUser віддав гроші ToUser
public class Settlement
{
    public int Id { get; set; }
    public int GroupId { get; set; }
    public Group Group { get; set; } = null!;

    public string FromUserId { get; set; } = string.Empty;
    public AppUser FromUser { get; set; } = null!;

    public string ToUserId { get; set; } = string.Empty;
    public AppUser ToUser { get; set; } = null!;

    public decimal Amount { get; set; }
    public DateTime CreatedAt { get; set; }
}
