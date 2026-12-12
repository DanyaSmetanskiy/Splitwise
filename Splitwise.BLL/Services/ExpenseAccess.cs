using Microsoft.EntityFrameworkCore;
using Splitwise.BLL.Exceptions;
using Splitwise.DAL;
using Splitwise.DAL.Entities;

namespace Splitwise.BLL.Services;

// Витрата існує (404) і користувач має до неї доступ (403):
// автор витрати, учасник її часток або учасник групи.
internal static class ExpenseAccess
{
    public static async Task<Expense> LoadAsync(AppDbContext db, string userId, int expenseId)
    {
        var expense = await db.Expenses
            .Include(e => e.Splits)
            .Include(e => e.Group).ThenInclude(g => g.Members).ThenInclude(m => m.User)
            .FirstOrDefaultAsync(e => e.Id == expenseId)
            ?? throw new NotFoundException($"Expense {expenseId} was not found.");

        var allowed = expense.PaidByUserId == userId
            || expense.Splits.Any(s => s.UserId == userId)
            || expense.Group.Members.Any(m => m.UserId == userId);

        if (!allowed)
            throw new ForbiddenException("You do not have access to this expense.");

        return expense;
    }
}
