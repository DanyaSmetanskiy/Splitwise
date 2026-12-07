using Splitwise.BLL.Dtos;
using Splitwise.BLL.Exceptions;
using Splitwise.BLL.Services;
using Splitwise.DAL;
using Splitwise.DAL.Entities;

namespace Splitwise.Tests;

public class CurrencyTests
{
    // Група з валютою groupCurrency: alice (власниця) + bob
    private static async Task<(AppDbContext db, AppUser a, int groupId)> SetupAsync(string? groupCurrency = null)
    {
        var db = TestHelper.CreateDb();
        var a = TestHelper.AddUser(db, "alice");
        var b = TestHelper.AddUser(db, "bob");

        var groups = new GroupService(db);
        var group = await groups.CreateAsync(a.Id, new CreateGroupDto("Trip", groupCurrency));
        await groups.AddMemberAsync(a.Id, group.Id, new AddMemberDto(b.Email!));
        return (db, a, group.Id);
    }

    [Fact]
    public async Task Group_DefaultCurrencyIsUah_AndCodeIsUppercased()
    {
        using var db = TestHelper.CreateDb();
        var a = TestHelper.AddUser(db, "alice");
        var groups = new GroupService(db);

        var def = await groups.CreateAsync(a.Id, new CreateGroupDto("A"));
        var usd = await groups.CreateAsync(a.Id, new CreateGroupDto("B", "usd"));

        Assert.Equal("UAH", def.Currency);
        Assert.Equal("USD", usd.Currency);
    }

    [Fact]
    public async Task ForeignCurrency_IsConvertedAndStored()
    {
        var (db, a, groupId) = await SetupAsync();
        using var _db = db;
        var rates = new FakeRateProvider { Rate = 49.4942m };
        var service = new ExpenseService(db, rates, TimeProvider.System);

        var e = await service.CreateAsync(a.Id, groupId, new CreateExpenseDto("Hotel", 100m, null, "eur"));

        Assert.Equal(4949.42m, e.Amount);
        Assert.Equal(100m, e.OriginalAmount);
        Assert.Equal("EUR", e.OriginalCurrency);
        Assert.Equal(49.4942m, e.ExchangeRate);
        Assert.Equal("UAH", e.GroupCurrency);
        Assert.Equal(e.Amount, e.Splits.Sum(s => s.Amount));
        Assert.Equal(1, rates.Calls);
    }

    [Fact]
    public async Task SameCurrency_DoesNotCallProvider()
    {
        var (db, a, groupId) = await SetupAsync();
        using var _db = db;
        var rates = new FakeRateProvider { Rate = 99m };
        var service = new ExpenseService(db, rates, TimeProvider.System);

        var noCurrency = await service.CreateAsync(a.Id, groupId, new CreateExpenseDto("A", 10m, null));
        var sameCurrency = await service.CreateAsync(a.Id, groupId, new CreateExpenseDto("B", 10m, null, "uah"));

        Assert.Equal(0, rates.Calls);
        Assert.Equal(1m, noCurrency.ExchangeRate);
        Assert.Equal(10m, sameCurrency.Amount);
    }

    [Fact]
    public async Task Conversion_RoundsAwayFromZero()
    {
        var (db, a, groupId) = await SetupAsync();
        using var _db = db;
        var rates = new FakeRateProvider { Rate = 0.5m };
        var service = new ExpenseService(db, rates, TimeProvider.System);

        // 0.05 * 0.5 = 0.025 -> 0.03 (а не 0.02, як було б при "до парного")
        var e = await service.CreateAsync(a.Id, groupId, new CreateExpenseDto("Gum", 0.05m, null, "EUR"));

        Assert.Equal(0.03m, e.Amount);
    }

    [Fact]
    public async Task ProviderFailure_NothingIsSaved()
    {
        var (db, a, groupId) = await SetupAsync();
        using var _db = db;
        var rates = new FakeRateProvider { Fail = true };
        var service = new ExpenseService(db, rates, TimeProvider.System);

        await Assert.ThrowsAsync<ExchangeRateUnavailableException>(() =>
            service.CreateAsync(a.Id, groupId, new CreateExpenseDto("Hotel", 100m, null, "EUR")));

        Assert.Empty(db.Expenses);
    }

    [Fact]
    public async Task FutureDate_UsesTodayInKyiv()
    {
        var (db, a, groupId) = await SetupAsync();
        using var _db = db;
        var rates = new FakeRateProvider { Rate = 40m };
        // 23:30 UTC 7 грудня = 01:30 8 грудня за Києвом
        var time = new FixedTimeProvider(new DateTimeOffset(2026, 12, 7, 23, 30, 0, TimeSpan.Zero));
        var service = new ExpenseService(db, rates, time);

        await service.CreateAsync(a.Id, groupId,
            new CreateExpenseDto("Trip", 10m, null, "USD", new DateOnly(2027, 1, 1)));

        Assert.Equal(new DateOnly(2026, 12, 8), rates.LastDate);
    }

    [Fact]
    public async Task PastDate_IsPassedToProvider()
    {
        var (db, a, groupId) = await SetupAsync();
        using var _db = db;
        var rates = new FakeRateProvider { Rate = 40m };
        var service = new ExpenseService(db, rates, TimeProvider.System);

        await service.CreateAsync(a.Id, groupId,
            new CreateExpenseDto("Trip", 10m, null, "USD", new DateOnly(2026, 11, 27)));

        Assert.Equal(new DateOnly(2026, 11, 27), rates.LastDate);
    }

    [Fact]
    public async Task DefaultDate_IsRejected_AndProviderNotCalled()
    {
        var (db, a, groupId) = await SetupAsync();
        using var _db = db;
        var rates = new FakeRateProvider();
        var service = new ExpenseService(db, rates, TimeProvider.System);

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            service.CreateAsync(a.Id, groupId, new CreateExpenseDto("X", 10m, null, "EUR", default(DateOnly))));

        Assert.Equal(0, rates.Calls);
    }
}
