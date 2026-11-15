using Microsoft.EntityFrameworkCore;
using Splitwise.BLL.Exceptions;
using Splitwise.DAL;
using Splitwise.DAL.Entities;

namespace Splitwise.BLL.Services;

// Спільна перевірка: група існує і користувач є її учасником
internal static class GroupAccess
{
    public static async Task<Group> GetForMemberAsync(AppDbContext db, string userId, int groupId)
    {
        var group = await db.Groups
            .Include(g => g.Members).ThenInclude(m => m.User)
            .FirstOrDefaultAsync(g => g.Id == groupId)
            ?? throw new NotFoundException($"Group {groupId} was not found.");

        if (group.Members.All(m => m.UserId != userId))
            throw new ForbiddenException("You are not a member of this group.");

        return group;
    }
}
