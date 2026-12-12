using Splitwise.BLL.Dtos;

namespace Splitwise.BLL.Interfaces;

public interface IGroupService
{
    Task<GroupDto> CreateAsync(string userId, CreateGroupDto dto);
    Task<List<GroupDto>> GetMyGroupsAsync(string userId);
    Task<GroupDto> GetByIdAsync(string userId, int groupId);
    Task<GroupDto> AddMemberAsync(string userId, int groupId, AddMemberDto dto);
}

public interface IExpenseService
{
    Task<ExpenseDto> CreateAsync(string userId, int groupId, CreateExpenseDto dto);
    Task<List<ExpenseDto>> GetByGroupAsync(string userId, int groupId);
    Task<ExpenseDto> GetByIdAsync(string userId, int expenseId);
}

public interface ISettlementService
{
    Task<SettlementDto> CreateAsync(string userId, int groupId, CreateSettlementDto dto);
}

public interface IBalanceService
{
    Task<GroupBalancesDto> GetBalancesAsync(string userId, int groupId);
}

// Провайдер курсів: сервіс витрат нічого не знає про HttpClient
public interface IExchangeRateProvider
{
    // Скільки одиниць валюти `to` за 1 одиницю валюти `from` на дату `date`
    Task<decimal> GetRateAsync(string from, string to, DateOnly date, CancellationToken ct = default);
}

// Тимчасове посилання на файл у сховищі
public record PresignedUrl(string Url, DateTimeOffset ExpiresAt);

// Файлове сховище: бізнес-логіка не знає, що всередині S3
public interface IFileStorageService
{
    Task UploadAsync(string key, Stream content, string contentType, CancellationToken ct = default);
    Task DeleteAsync(string key, CancellationToken ct = default);
    Task<PresignedUrl> GetDownloadUrlAsync(string key, CancellationToken ct = default);
}

public interface IReceiptService
{
    Task<ReceiptDto> UploadAsync(string userId, int expenseId, ReceiptUpload? file, CancellationToken ct = default);
    Task<ReceiptDto> GetAsync(string userId, int expenseId, CancellationToken ct = default);
    Task DeleteAsync(string userId, int expenseId, CancellationToken ct = default);
}
