using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Splitwise.BLL.Dtos;
using Splitwise.BLL.Exceptions;
using Splitwise.BLL.Interfaces;
using Splitwise.DAL;
using Splitwise.DAL.Entities;

namespace Splitwise.BLL.Services;

public class ReceiptService(
    AppDbContext db,
    IFileStorageService storage,
    IOptions<StorageOptions> options,
    ILogger<ReceiptService> logger) : IReceiptService
{
    public async Task<ReceiptDto> UploadAsync(string userId, int expenseId, ReceiptUpload? file, CancellationToken ct = default)
    {
        // 404 / 403 -- ще до будь-якого звернення до сховища
        var expense = await ExpenseAccess.LoadAsync(db, userId, expenseId);

        var validated = await ReceiptFileValidator.ValidateAsync(
            file?.Content, file?.Length ?? 0, file?.FileName, options.Value.MaxFileSizeBytes, ct);

        // Ключ генерує сервер, ім'я від користувача в ключ не потрапляє
        var newKey = $"receipts/{expense.Id}/{Guid.NewGuid():N}.{validated.Extension}";

        // Збій сховища -> StorageUnavailableException (503), БД не чіпаємо
        await storage.UploadAsync(newKey, file!.Content!, validated.ContentType, ct);

        var oldKey = expense.ReceiptKey;
        expense.ReceiptKey = newKey;
        expense.ReceiptContentType = validated.ContentType;
        expense.ReceiptFileName = validated.FileName;

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch
        {
            // не лишаємо "сироту" в бакеті
            await TryDeleteQuietlyAsync(newKey);
            throw;
        }

        // Заміна чека: старий об'єкт прибираємо
        if (oldKey is not null)
            await TryDeleteQuietlyAsync(oldKey);

        return await BuildDtoAsync(expense, ct);
    }

    public async Task<ReceiptDto> GetAsync(string userId, int expenseId, CancellationToken ct = default)
    {
        var expense = await ExpenseAccess.LoadAsync(db, userId, expenseId);
        if (expense.ReceiptKey is null)
            throw new NotFoundException("This expense has no receipt.");

        return await BuildDtoAsync(expense, ct);
    }

    public async Task DeleteAsync(string userId, int expenseId, CancellationToken ct = default)
    {
        var expense = await ExpenseAccess.LoadAsync(db, userId, expenseId);
        if (expense.ReceiptKey is null)
            throw new NotFoundException("This expense has no receipt.");

        // Спершу сховище (при збої -> 503 і БД не змінюється), потім БД
        await storage.DeleteAsync(expense.ReceiptKey, ct);

        expense.ReceiptKey = null;
        expense.ReceiptContentType = null;
        expense.ReceiptFileName = null;
        await db.SaveChangesAsync(ct);
    }

    private async Task<ReceiptDto> BuildDtoAsync(Expense expense, CancellationToken ct)
    {
        var url = await storage.GetDownloadUrlAsync(expense.ReceiptKey!, ct);
        return new ReceiptDto(url.Url, url.ExpiresAt, expense.ReceiptContentType!, expense.ReceiptFileName!);
    }

    private async Task TryDeleteQuietlyAsync(string key)
    {
        try
        {
            await storage.DeleteAsync(key);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Could not delete object {Key} from storage", key);
        }
    }
}
