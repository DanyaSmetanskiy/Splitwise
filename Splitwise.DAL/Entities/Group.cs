namespace Splitwise.DAL.Entities;

public class Group
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string CreatedByUserId { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }

    public List<GroupMember> Members { get; set; } = new();
    public List<Expense> Expenses { get; set; } = new();
}
