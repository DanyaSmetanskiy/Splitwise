using Microsoft.EntityFrameworkCore;
using Splitwise.BLL.Dtos;
using Splitwise.BLL.Interfaces;
using Splitwise.DAL;

namespace Splitwise.BLL.Services;

public class BalanceService(AppDbContext db) : IBalanceService
{
    // баланс = сплачено - винен за витрати + переказано іншим - отримано від інших
    public async Task<GroupBalancesDto> GetBalancesAsync(string userId, int groupId)
    {
        var group = await GroupAccess.GetForMemberAsync(db, userId, groupId);

        var net = group.Members.ToDictionary(m => m.UserId, _ => 0m);

        var paid = await db.Expenses.Where(e => e.GroupId == groupId)
            .Select(e => new { e.PaidByUserId, e.Amount }).ToListAsync();
        foreach (var p in paid)
            net[p.PaidByUserId] = net.GetValueOrDefault(p.PaidByUserId) + p.Amount;

        var owed = await db.ExpenseSplits.Where(s => s.Expense.GroupId == groupId)
            .Select(s => new { s.UserId, s.Amount }).ToListAsync();
        foreach (var o in owed)
            net[o.UserId] = net.GetValueOrDefault(o.UserId) - o.Amount;

        var settlements = await db.Settlements.Where(s => s.GroupId == groupId)
            .Select(s => new { s.FromUserId, s.ToUserId, s.Amount }).ToListAsync();
        foreach (var s in settlements)
        {
            net[s.FromUserId] = net.GetValueOrDefault(s.FromUserId) + s.Amount;
            net[s.ToUserId] = net.GetValueOrDefault(s.ToUserId) - s.Amount;
        }

        var balances = group.Members
            .Select(m => new BalanceDto(m.UserId, m.User.Email ?? "", net[m.UserId]))
            .ToList();

        return new GroupBalancesDto(balances, DebtSimplifier.Simplify(net));
    }
}
