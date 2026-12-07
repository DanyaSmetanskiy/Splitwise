using Microsoft.EntityFrameworkCore;
using Splitwise.BLL.Dtos;
using Splitwise.BLL.Exceptions;
using Splitwise.BLL.Interfaces;
using Splitwise.DAL;
using Splitwise.DAL.Entities;

namespace Splitwise.BLL.Services;

public class GroupService(AppDbContext db) : IGroupService
{
    public async Task<GroupDto> CreateAsync(string userId, CreateGroupDto dto)
    {
        var group = new Group
        {
            Name = dto.Name.Trim(),
            Currency = (dto.Currency ?? CurrencyDefaults.Group).Trim().ToUpperInvariant(),
            CreatedByUserId = userId,
            CreatedAt = DateTime.UtcNow
        };
        group.Members.Add(new GroupMember { UserId = userId });

        db.Groups.Add(group);
        await db.SaveChangesAsync();

        return await GetByIdAsync(userId, group.Id);
    }

    public async Task<List<GroupDto>> GetMyGroupsAsync(string userId)
    {
        var groups = await db.Groups
            .Where(g => g.Members.Any(m => m.UserId == userId))
            .Include(g => g.Members).ThenInclude(m => m.User)
            .AsNoTracking()
            .OrderBy(g => g.Id)
            .ToListAsync();

        return groups.Select(ToDto).ToList();
    }

    public async Task<GroupDto> GetByIdAsync(string userId, int groupId)
    {
        var group = await GroupAccess.GetForMemberAsync(db, userId, groupId);
        return ToDto(group);
    }

    public async Task<GroupDto> AddMemberAsync(string userId, int groupId, AddMemberDto dto)
    {
        var group = await GroupAccess.GetForMemberAsync(db, userId, groupId);

        var email = dto.Email.Trim().ToLower();
        var user = await db.Users.FirstOrDefaultAsync(u => u.Email!.ToLower() == email)
            ?? throw new NotFoundException($"User with email '{dto.Email}' was not found.");

        if (group.Members.Any(m => m.UserId == user.Id))
            throw new ConflictException("User is already a member of this group.");

        group.Members.Add(new GroupMember { GroupId = groupId, UserId = user.Id });
        await db.SaveChangesAsync();

        return await GetByIdAsync(userId, groupId);
    }

    private static GroupDto ToDto(Group g) => new(
        g.Id,
        g.Name,
        g.Currency,
        g.CreatedAt,
        g.Members.Select(m => new MemberDto(m.UserId, m.User.Email ?? m.User.UserName ?? "")).ToList());
}
