namespace Splitwise.DAL.Entities;

public class Expense
{
    public int Id { get; set; }
    public int GroupId { get; set; }
    public Group Group { get; set; } = null!;

    public string PaidByUserId { get; set; } = string.Empty;
    public AppUser PaidBy { get; set; } = null!;

    public string Description { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public DateTime CreatedAt { get; set; }

    public List<ExpenseSplit> Splits { get; set; } = new();
}
