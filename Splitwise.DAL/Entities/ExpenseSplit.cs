namespace Splitwise.DAL.Entities;

// Скільки конкретний користувач винен за конкретну витрату
public class ExpenseSplit
{
    public int Id { get; set; }
    public int ExpenseId { get; set; }
    public Expense Expense { get; set; } = null!;

    public string UserId { get; set; } = string.Empty;
    public AppUser User { get; set; } = null!;

    public decimal Amount { get; set; }
}
