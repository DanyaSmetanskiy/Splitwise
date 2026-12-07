using Splitwise.BLL.Dtos;
using Splitwise.BLL.Exceptions;
using Splitwise.BLL.Services;
using Splitwise.DAL;
using Splitwise.DAL.Entities;

namespace Splitwise.Tests;

public class ExpenseAndBalanceTests
{
    private static ExpenseService Expenses(AppDbContext db) =>
        new(db, new FakeRateProvider(), TimeProvider.System);

    // Група: alice (власниця), bob, carol
    private static async Task<(AppDbContext db, AppUser a, AppUser b, AppUser c, int groupId)> SetupAsync()
    {
        var db = TestHelper.CreateDb();
        var a = TestHelper.AddUser(db, "alice");
        var b = TestHelper.AddUser(db, "bob");
        var c = TestHelper.AddUser(db, "carol");

        var groups = new GroupService(db);
        var group = await groups.CreateAsync(a.Id, new CreateGroupDto("Trip"));
        await groups.AddMemberAsync(a.Id, group.Id, new AddMemberDto(b.Email!));
        await groups.AddMemberAsync(a.Id, group.Id, new AddMemberDto(c.Email!));
        return (db, a, b, c, group.Id);
    }

    [Fact]
    public void SplitEqually_DistributesRemainderAndKeepsTotal()
    {
        var shares = ExpenseService.SplitEqually(100m, new[] { "a", "b", "c" });

        Assert.Equal(100m, shares.Sum(s => s.Amount));
        Assert.Equal(33.34m, shares[0].Amount);
        Assert.Equal(33.33m, shares[1].Amount);
        Assert.Equal(33.33m, shares[2].Amount);
    }

    [Fact]
    public async Task CreateExpense_DefaultsToAllMembers()
    {
        var (db, a, _, _, groupId) = await SetupAsync();
        using var _db = db;

        var expense = await Expenses(db)
            .CreateAsync(a.Id, groupId, new CreateExpenseDto("Dinner", 90m, null));

        Assert.Equal(3, expense.Splits.Count);
        Assert.All(expense.Splits, s => Assert.Equal(30m, s.Amount));
        Assert.Equal(a.Id, expense.PaidByUserId);
    }

    [Fact]
    public async Task CreateExpense_ByNonMember_ThrowsForbidden()
    {
        var (db, _, _, _, groupId) = await SetupAsync();
        using var _db = db;
        var eve = TestHelper.AddUser(db, "eve");

        await Assert.ThrowsAsync<ForbiddenException>(() => Expenses(db)
            .CreateAsync(eve.Id, groupId, new CreateExpenseDto("Hack", 10m, null)));
    }

    [Fact]
    public async Task CreateExpense_ParticipantOutsideGroup_ThrowsBusinessRule()
    {
        var (db, a, _, _, groupId) = await SetupAsync();
        using var _db = db;
        var eve = TestHelper.AddUser(db, "eve");

        await Assert.ThrowsAsync<BusinessRuleException>(() => Expenses(db)
            .CreateAsync(a.Id, groupId, new CreateExpenseDto("Dinner", 10m, new List<string> { eve.Id })));
    }

    [Fact]
    public async Task Balances_AfterExpenseAndSettlement_AreCorrect()
    {
        var (db, a, b, c, groupId) = await SetupAsync();
        using var _db = db;

        // alice заплатила 90, ділимо на трьох -> alice +60, bob -30, carol -30
        await Expenses(db).CreateAsync(a.Id, groupId, new CreateExpenseDto("Dinner", 90m, null));
        // bob повертає alice 30 -> bob 0, alice +30
        await new SettlementService(db).CreateAsync(b.Id, groupId, new CreateSettlementDto(a.Id, 30m));

        var result = await new BalanceService(db).GetBalancesAsync(a.Id, groupId);

        Assert.Equal(30m, result.Balances.Single(x => x.UserId == a.Id).Balance);
        Assert.Equal(0m, result.Balances.Single(x => x.UserId == b.Id).Balance);
        Assert.Equal(-30m, result.Balances.Single(x => x.UserId == c.Id).Balance);

        var debt = Assert.Single(result.Debts);
        Assert.Equal(c.Id, debt.FromUserId);
        Assert.Equal(a.Id, debt.ToUserId);
        Assert.Equal(30m, debt.Amount);
    }

    [Fact]
    public async Task Settlement_ToSelf_ThrowsBusinessRule()
    {
        var (db, a, _, _, groupId) = await SetupAsync();
        using var _db = db;

        await Assert.ThrowsAsync<BusinessRuleException>(() => new SettlementService(db)
            .CreateAsync(a.Id, groupId, new CreateSettlementDto(a.Id, 5m)));
    }

    [Fact]
    public void DebtSimplifier_ProducesMinimalTransfers()
    {
        var balances = new Dictionary<string, decimal> { ["a"] = 50m, ["b"] = -20m, ["c"] = -30m };

        var debts = DebtSimplifier.Simplify(balances);

        Assert.Equal(2, debts.Count);
        Assert.Equal(50m, debts.Sum(d => d.Amount));
        Assert.All(debts, d => Assert.Equal("a", d.ToUserId));
    }
}
