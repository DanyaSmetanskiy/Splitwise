using Microsoft.EntityFrameworkCore;
using Splitwise.BLL.Dtos;
using Splitwise.BLL.Exceptions;
using Splitwise.BLL.Interfaces;
using Splitwise.DAL;
using Splitwise.DAL.Entities;

namespace Splitwise.BLL.Services;

public class ExpenseService(AppDbContext db, IExchangeRateProvider rates, TimeProvider time) : IExpenseService
{
    public async Task<ExpenseDto> CreateAsync(string userId, int groupId, CreateExpenseDto dto)
    {
        var group = await GroupAccess.GetForMemberAsync(db, userId, groupId);

        if (dto.Date is { } explicitDate && explicitDate == default)
            throw new BusinessRuleException("Expense date is not valid.");

        var memberIds = group.Members.Select(m => m.UserId).ToList();
        var participants = dto.ParticipantUserIds is { Count: > 0 }
            ? dto.ParticipantUserIds.Distinct().ToList()
            : memberIds;

        if (participants.Except(memberIds).Any())
            throw new BusinessRuleException("All participants must be members of the group.");

        var currency = (dto.Currency ?? group.Currency).Trim().ToUpperInvariant();
        var original = Math.Round(dto.Amount, 2, MidpointRounding.AwayFromZero);

        var rate = 1m;
        if (currency != group.Currency)
        {
            // Для дати в майбутньому беремо сьогоднішню (за Києвом)
            var today = KyivClock.Today(time);
            var requested = dto.Date ?? today;
            var date = requested > today ? today : requested;

            rate = await rates.GetRateAsync(currency, group.Currency, date);
        }

        var amount = Math.Round(original * rate, 2, MidpointRounding.AwayFromZero);
        if (amount <= 0)
            throw new BusinessRuleException("Amount is too small after conversion.");

        var expense = new Expense
        {
            GroupId = groupId,
            PaidByUserId = userId,
            Description = dto.Description.Trim(),
            Amount = amount,
            OriginalAmount = original,
            OriginalCurrency = currency,
            ExchangeRate = rate,
            CreatedAt = DateTime.UtcNow
        };

        // Частки рахуємо від суми у валюті групи -> їх сума завжди = Amount
        foreach (var (participantId, share) in SplitEqually(amount, participants))
            expense.Splits.Add(new ExpenseSplit { UserId = participantId, Amount = share });

        db.Expenses.Add(expense);
        await db.SaveChangesAsync();

        var payerEmail = group.Members.First(m => m.UserId == userId).User.Email ?? "";
        return ToDto(expense, payerEmail, group.Currency);
    }

    public async Task<List<ExpenseDto>> GetByGroupAsync(string userId, int groupId)
    {
        var group = await GroupAccess.GetForMemberAsync(db, userId, groupId);
        var emails = group.Members.ToDictionary(m => m.UserId, m => m.User.Email ?? "");

        var expenses = await db.Expenses
            .Where(e => e.GroupId == groupId)
            .Include(e => e.Splits)
            .AsNoTracking()
            .OrderByDescending(e => e.CreatedAt)
            .ToListAsync();

        return expenses
            .Select(e => ToDto(e, emails.GetValueOrDefault(e.PaidByUserId, ""), group.Currency))
            .ToList();
    }

    public async Task<ExpenseDto> GetByIdAsync(string userId, int expenseId)
    {
        var expense = await ExpenseAccess.LoadAsync(db, userId, expenseId);
        var payerEmail = expense.Group.Members
            .FirstOrDefault(m => m.UserId == expense.PaidByUserId)?.User.Email ?? "";
        return ToDto(expense, payerEmail, expense.Group.Currency);
    }

    // Ділимо порівну в копійках; залишок (1 коп.) роздаємо першим учасникам,
    // тому сума часток завжди дорівнює сумі витрати.
    public static List<(string UserId, decimal Amount)> SplitEqually(decimal amount, IReadOnlyList<string> userIds)
    {
        var cents = (long)Math.Round(amount * 100, MidpointRounding.AwayFromZero);
        var baseCents = cents / userIds.Count;
        var remainder = (int)(cents % userIds.Count);

        return userIds
            .Select((id, i) => (UserId: id, Amount: (baseCents + (i < remainder ? 1 : 0)) / 100m))
            .ToList();
    }

    private static ExpenseDto ToDto(Expense e, string payerEmail, string groupCurrency) => new(
        e.Id, e.Description, e.Amount, e.PaidByUserId, payerEmail, e.CreatedAt,
        e.Splits.Select(s => new SplitDto(s.UserId, s.Amount)).ToList(),
        e.OriginalAmount, e.OriginalCurrency, e.ExchangeRate, groupCurrency,
        e.ReceiptKey != null);
}
