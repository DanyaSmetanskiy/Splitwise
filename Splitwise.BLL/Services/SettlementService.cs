using Splitwise.BLL.Dtos;
using Splitwise.BLL.Exceptions;
using Splitwise.BLL.Interfaces;
using Splitwise.DAL;
using Splitwise.DAL.Entities;

namespace Splitwise.BLL.Services;

public class SettlementService(AppDbContext db) : ISettlementService
{
    public async Task<SettlementDto> CreateAsync(string userId, int groupId, CreateSettlementDto dto)
    {
        var group = await GroupAccess.GetForMemberAsync(db, userId, groupId);

        if (dto.ToUserId == userId)
            throw new BusinessRuleException("You cannot settle up with yourself.");

        if (group.Members.All(m => m.UserId != dto.ToUserId))
            throw new BusinessRuleException("Recipient must be a member of the group.");

        var settlement = new Settlement
        {
            GroupId = groupId,
            FromUserId = userId,
            ToUserId = dto.ToUserId,
            Amount = Math.Round(dto.Amount, 2),
            CreatedAt = DateTime.UtcNow
        };

        db.Settlements.Add(settlement);
        await db.SaveChangesAsync();

        return new SettlementDto(settlement.Id, settlement.FromUserId, settlement.ToUserId,
            settlement.Amount, settlement.CreatedAt);
    }
}
