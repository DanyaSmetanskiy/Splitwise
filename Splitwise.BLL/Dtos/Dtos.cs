namespace Splitwise.BLL.Dtos;

// ---- Вхідні DTO (валідуються FluentValidation) ----
public record CreateGroupDto(string Name);
public record AddMemberDto(string Email);
// ParticipantUserIds = null/порожньо -> ділимо порівну між усіма учасниками групи
public record CreateExpenseDto(string Description, decimal Amount, List<string>? ParticipantUserIds);
public record CreateSettlementDto(string ToUserId, decimal Amount);

// ---- Вихідні DTO ----
public record MemberDto(string UserId, string Email);
public record GroupDto(int Id, string Name, DateTime CreatedAt, List<MemberDto> Members);
public record SplitDto(string UserId, decimal Amount);
public record ExpenseDto(int Id, string Description, decimal Amount, string PaidByUserId,
    string PaidByEmail, DateTime CreatedAt, List<SplitDto> Splits);
public record SettlementDto(int Id, string FromUserId, string ToUserId, decimal Amount, DateTime CreatedAt);
public record BalanceDto(string UserId, string Email, decimal Balance);
public record DebtDto(string FromUserId, string ToUserId, decimal Amount);
public record GroupBalancesDto(List<BalanceDto> Balances, List<DebtDto> Debts);
