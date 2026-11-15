using Microsoft.EntityFrameworkCore;
using Splitwise.BLL.Dtos;
using Splitwise.BLL.Exceptions;
using Splitwise.BLL.Interfaces;
using Splitwise.DAL;
using Splitwise.DAL.Entities;

namespace Splitwise.BLL.Services;

public class ExpenseService(AppDbContext db) : IExpenseService
{
    public async Task<ExpenseDto> CreateAsync(string userId, int groupId, CreateExpenseDto dto)
    {
        var group = await GroupAccess.GetForMemberAsync(db, userId, groupId);

        var memberIds = group.Members.Select(m => m.UserId).ToList();
        var participants = dto.ParticipantUserIds is { Count: > 0 }
            ? dto.ParticipantUserIds.Distinct().ToList()
            : memberIds;

        if (participants.Except(memberIds).Any())
            throw new BusinessRuleException("All participants must be members of the group.");

        var amount = Math.Round(dto.Amount, 2);

        var expense = new Expense
        {
            GroupId = groupId,
            PaidByUserId = userId,
            Description = dto.Description.Trim(),
            Amount = amount,
            CreatedAt = DateTime.UtcNow
        };

        foreach (var (participantId, share) in SplitEqually(amount, participants))
            expense.Splits.Add(new ExpenseSplit { UserId = participantId, Amount = share });

        db.Expenses.Add(expense);
        await db.SaveChangesAsync();

        var payerEmail = group.Members.First(m => m.UserId == userId).User.Email ?? "";
        return ToDto(expense, payerEmail);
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

        return expenses.Select(e => ToDto(e, emails.GetValueOrDefault(e.PaidByUserId, ""))).ToList();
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

    private static ExpenseDto ToDto(Expense e, string payerEmail) => new(
        e.Id, e.Description, e.Amount, e.PaidByUserId, payerEmail, e.CreatedAt,
        e.Splits.Select(s => new SplitDto(s.UserId, s.Amount)).ToList());
}
