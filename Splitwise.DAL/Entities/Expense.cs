namespace Splitwise.DAL.Entities;

public class Expense
{
    public int Id { get; set; }
    public int GroupId { get; set; }
    public Group Group { get; set; } = null!;

    public string PaidByUserId { get; set; } = string.Empty;
    public AppUser PaidBy { get; set; } = null!;

    public string Description { get; set; } = string.Empty;

    // Сума у ВАЛЮТІ ГРУПИ (це і є "TotalCost"; баланси рахуються з неї)
    public decimal Amount { get; set; }

    // Те, що ввів користувач, і курс на момент створення
    public decimal OriginalAmount { get; set; }
    public string OriginalCurrency { get; set; } = "UAH";
    // Скільки одиниць валюти групи за 1 одиницю початкової валюти
    public decimal ExchangeRate { get; set; } = 1m;

    public DateTime CreatedAt { get; set; }

    // Метадані фото чека (сам файл лежить у приватному бакеті; усе nullable)
    public string? ReceiptKey { get; set; }          // receipts/{expenseId}/{guid}.{ext}
    public string? ReceiptContentType { get; set; }  // image/jpeg | image/png | image/webp
    public string? ReceiptFileName { get; set; }     // очищене початкове ім'я

    public List<ExpenseSplit> Splits { get; set; } = new();
}
