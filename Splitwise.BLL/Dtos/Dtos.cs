namespace Splitwise.BLL.Dtos;

// ---- Вхідні DTO (валідуються FluentValidation) ----
// Currency = null -> "UAH"
public record CreateGroupDto(string Name, string? Currency = null);
public record AddMemberDto(string Email);
// ParticipantUserIds = null/порожньо -> ділимо порівну між усіма учасниками групи
// Currency = null -> валюта групи; Date = null -> сьогодні (за Києвом)
public record CreateExpenseDto(string Description, decimal Amount, List<string>? ParticipantUserIds,
    string? Currency = null, DateOnly? Date = null);
public record CreateSettlementDto(string ToUserId, decimal Amount);

// Файл чека, який контролер передає в бізнес-логіку (BLL не знає про IFormFile)
public record ReceiptUpload(Stream? Content, long Length, string? FileName);

// ---- Вихідні DTO ----
public record MemberDto(string UserId, string Email);
public record GroupDto(int Id, string Name, string Currency, DateTime CreatedAt, List<MemberDto> Members);
public record SplitDto(string UserId, decimal Amount);
// Amount = сума у валюті групи (GroupCurrency); Original* = те, що ввів користувач
public record ExpenseDto(int Id, string Description, decimal Amount, string PaidByUserId,
    string PaidByEmail, DateTime CreatedAt, List<SplitDto> Splits,
    decimal OriginalAmount, string OriginalCurrency, decimal ExchangeRate, string GroupCurrency,
    bool HasReceipt);
public record ReceiptDto(string Url, DateTimeOffset ExpiresAt, string ContentType, string FileName);
public record SettlementDto(int Id, string FromUserId, string ToUserId, decimal Amount, DateTime CreatedAt);
public record BalanceDto(string UserId, string Email, decimal Balance);
public record DebtDto(string FromUserId, string ToUserId, decimal Amount);
public record GroupBalancesDto(List<BalanceDto> Balances, List<DebtDto> Debts);
