using Splitwise.BLL.Dtos;
using Splitwise.BLL.Exceptions;
using Splitwise.BLL.Services;

namespace Splitwise.Tests;

public class GroupServiceTests
{
    [Fact]
    public async Task Create_AddsCreatorAsMember()
    {
        using var db = TestHelper.CreateDb();
        var alice = TestHelper.AddUser(db, "alice");

        var group = await new GroupService(db).CreateAsync(alice.Id, new CreateGroupDto("Trip"));

        Assert.Equal("Trip", group.Name);
        Assert.Single(group.Members);
        Assert.Equal(alice.Id, group.Members[0].UserId);
    }

    [Fact]
    public async Task AddMember_UnknownEmail_ThrowsNotFound()
    {
        using var db = TestHelper.CreateDb();
        var alice = TestHelper.AddUser(db, "alice");
        var service = new GroupService(db);
        var group = await service.CreateAsync(alice.Id, new CreateGroupDto("Trip"));

        await Assert.ThrowsAsync<NotFoundException>(() =>
            service.AddMemberAsync(alice.Id, group.Id, new AddMemberDto("nobody@test.com")));
    }

    [Fact]
    public async Task AddMember_Twice_ThrowsConflict()
    {
        using var db = TestHelper.CreateDb();
        var alice = TestHelper.AddUser(db, "alice");
        var bob = TestHelper.AddUser(db, "bob");
        var service = new GroupService(db);
        var group = await service.CreateAsync(alice.Id, new CreateGroupDto("Trip"));

        await service.AddMemberAsync(alice.Id, group.Id, new AddMemberDto(bob.Email!));

        await Assert.ThrowsAsync<ConflictException>(() =>
            service.AddMemberAsync(alice.Id, group.Id, new AddMemberDto(bob.Email!)));
    }

    [Fact]
    public async Task GetById_NotMember_ThrowsForbidden()
    {
        using var db = TestHelper.CreateDb();
        var alice = TestHelper.AddUser(db, "alice");
        var eve = TestHelper.AddUser(db, "eve");
        var service = new GroupService(db);
        var group = await service.CreateAsync(alice.Id, new CreateGroupDto("Trip"));

        await Assert.ThrowsAsync<ForbiddenException>(() => service.GetByIdAsync(eve.Id, group.Id));
    }

    [Fact]
    public async Task GetById_UnknownGroup_ThrowsNotFound()
    {
        using var db = TestHelper.CreateDb();
        var alice = TestHelper.AddUser(db, "alice");

        await Assert.ThrowsAsync<NotFoundException>(() => new GroupService(db).GetByIdAsync(alice.Id, 999));
    }
}
