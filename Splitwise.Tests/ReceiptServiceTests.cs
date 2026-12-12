using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using Splitwise.BLL.Dtos;
using Splitwise.BLL.Exceptions;
using Splitwise.BLL.Interfaces;
using Splitwise.BLL.Services;
using Splitwise.DAL;
using Splitwise.DAL.Entities;

namespace Splitwise.Tests;

// БД, яка вміє "падати" при збереженні, і рахує виклики SaveChanges
public class ControllableDb(DbContextOptions<AppDbContext> options) : AppDbContext(options)
{
    public bool FailOnSave { get; set; }
    public int SaveCalls { get; set; }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        SaveCalls++;
        return FailOnSave
            ? throw new InvalidOperationException("db down")
            : base.SaveChangesAsync(cancellationToken);
    }
}

public class ReceiptServiceTests
{
    private static ControllableDb NewDb() =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    private static ReceiptService Create(AppDbContext db, Mock<IFileStorageService> storage) =>
        new(db, storage.Object, Options.Create(new StorageOptions()), NullLogger<ReceiptService>.Instance);

    private static Mock<IFileStorageService> NewStorage()
    {
        var storage = new Mock<IFileStorageService>();
        storage.Setup(s => s.GetDownloadUrlAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string key, CancellationToken _) =>
                new PresignedUrl($"https://s3.test/{key}?sig=1", DateTimeOffset.UtcNow.AddMinutes(15)));
        return storage;
    }

    private static ReceiptUpload Jpeg(string name = "check.jpg")
    {
        var data = ReceiptFileValidatorTests.Jpeg();
        return new ReceiptUpload(new MemoryStream(data), data.Length, name);
    }

    // alice (платила) + bob у групі; eve -- стороння
    private static async Task<(ControllableDb db, AppUser alice, AppUser bob, AppUser eve, int expenseId)> SetupAsync()
    {
        var db = NewDb();
        var alice = TestHelper.AddUser(db, "alice");
        var bob = TestHelper.AddUser(db, "bob");
        var eve = TestHelper.AddUser(db, "eve");

        var groups = new GroupService(db);
        var group = await groups.CreateAsync(alice.Id, new CreateGroupDto("Trip"));
        await groups.AddMemberAsync(alice.Id, group.Id, new AddMemberDto(bob.Email!));

        var expense = await new ExpenseService(db, new FakeRateProvider(), TimeProvider.System)
            .CreateAsync(alice.Id, group.Id, new CreateExpenseDto("Dinner", 90m, null));

        db.SaveCalls = 0;
        return (db, alice, bob, eve, expense.Id);
    }

    [Fact]
    public async Task Upload_StoresFileAndMetadata()
    {
        var (db, alice, _, _, expenseId) = await SetupAsync();
        using var _db = db;
        var storage = NewStorage();

        var dto = await Create(db, storage).UploadAsync(alice.Id, expenseId, Jpeg("../x/check.jpg"));

        var saved = await db.Expenses.SingleAsync(e => e.Id == expenseId);
        Assert.StartsWith($"receipts/{expenseId}/", saved.ReceiptKey);
        Assert.EndsWith(".jpg", saved.ReceiptKey);
        Assert.Equal("image/jpeg", saved.ReceiptContentType);
        Assert.Equal("check.jpg", saved.ReceiptFileName); // шлях прибрано
        Assert.DoesNotContain("sig=", saved.ReceiptKey); // у БД немає presigned URL
        Assert.Equal("image/jpeg", dto.ContentType);
        storage.Verify(s => s.UploadAsync(saved.ReceiptKey!, It.IsAny<Stream>(), "image/jpeg", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Upload_ByGroupMember_Allowed()
    {
        var (db, _, bob, _, expenseId) = await SetupAsync();
        using var _db = db;

        var dto = await Create(db, NewStorage()).UploadAsync(bob.Id, expenseId, Jpeg());

        Assert.NotEmpty(dto.Url);
    }

    [Fact]
    public async Task Replace_DeletesOldObject()
    {
        var (db, alice, _, _, expenseId) = await SetupAsync();
        using var _db = db;
        var storage = NewStorage();
        var service = Create(db, storage);

        await service.UploadAsync(alice.Id, expenseId, Jpeg());
        var oldKey = (await db.Expenses.SingleAsync()).ReceiptKey!;

        await service.UploadAsync(alice.Id, expenseId, Jpeg());
        var newKey = (await db.Expenses.SingleAsync()).ReceiptKey!;

        Assert.NotEqual(oldKey, newKey);
        storage.Verify(s => s.DeleteAsync(oldKey, It.IsAny<CancellationToken>()), Times.Once);
        storage.Verify(s => s.DeleteAsync(newKey, It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task DbFailure_RemovesNewlyUploadedObject()
    {
        var (db, alice, _, _, expenseId) = await SetupAsync();
        using var _db = db;
        var storage = NewStorage();
        string? uploadedKey = null;
        storage.Setup(s => s.UploadAsync(It.IsAny<string>(), It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Callback<string, Stream, string, CancellationToken>((key, _, _, _) => uploadedKey = key)
            .Returns(Task.CompletedTask);
        db.FailOnSave = true;

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            Create(db, storage).UploadAsync(alice.Id, expenseId, Jpeg()));

        Assert.NotNull(uploadedKey);
        storage.Verify(s => s.DeleteAsync(uploadedKey!, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task StorageFailure_Gives503_WithoutSaving()
    {
        var (db, alice, _, _, expenseId) = await SetupAsync();
        using var _db = db;
        var storage = NewStorage();
        storage.Setup(s => s.UploadAsync(It.IsAny<string>(), It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new StorageUnavailableException("down"));

        var ex = await Assert.ThrowsAsync<StorageUnavailableException>(() =>
            Create(db, storage).UploadAsync(alice.Id, expenseId, Jpeg()));

        Assert.Equal(503, ex.StatusCode);
        Assert.Equal(0, db.SaveCalls);
        Assert.Null((await db.Expenses.SingleAsync()).ReceiptKey);
    }

    [Fact]
    public async Task Stranger_Gets403_AndStorageIsNeverCalled()
    {
        var (db, _, _, eve, expenseId) = await SetupAsync();
        using var _db = db;
        var storage = NewStorage();
        var service = Create(db, storage);

        await Assert.ThrowsAsync<ForbiddenException>(() => service.UploadAsync(eve.Id, expenseId, Jpeg()));
        await Assert.ThrowsAsync<ForbiddenException>(() => service.GetAsync(eve.Id, expenseId));
        await Assert.ThrowsAsync<ForbiddenException>(() => service.DeleteAsync(eve.Id, expenseId));

        storage.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task UnknownExpense_Gives404()
    {
        var (db, alice, _, _, _) = await SetupAsync();
        using var _db = db;

        await Assert.ThrowsAsync<NotFoundException>(() =>
            Create(db, NewStorage()).UploadAsync(alice.Id, 9999, Jpeg()));
    }

    [Fact]
    public async Task FakeImage_Gives400_AndStorageIsNeverCalled()
    {
        var (db, alice, _, _, expenseId) = await SetupAsync();
        using var _db = db;
        var storage = NewStorage();
        var fake = "not an image at all"u8.ToArray();

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            Create(db, storage).UploadAsync(alice.Id, expenseId,
                new ReceiptUpload(new MemoryStream(fake), fake.Length, "evil.jpg")));

        storage.Verify(s => s.UploadAsync(It.IsAny<string>(), It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task MissingFile_Gives400()
    {
        var (db, alice, _, _, expenseId) = await SetupAsync();
        using var _db = db;

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            Create(db, NewStorage()).UploadAsync(alice.Id, expenseId, null));
    }

    [Fact]
    public async Task Get_WithoutReceipt_Gives404()
    {
        var (db, alice, _, _, expenseId) = await SetupAsync();
        using var _db = db;

        await Assert.ThrowsAsync<NotFoundException>(() =>
            Create(db, NewStorage()).GetAsync(alice.Id, expenseId));
    }

    [Fact]
    public async Task Get_ReturnsPresignedUrl_AndHasReceiptIsTrue()
    {
        var (db, alice, _, _, expenseId) = await SetupAsync();
        using var _db = db;
        var service = Create(db, NewStorage());
        await service.UploadAsync(alice.Id, expenseId, Jpeg());

        var dto = await service.GetAsync(alice.Id, expenseId);
        var expense = await new ExpenseService(db, new FakeRateProvider(), TimeProvider.System)
            .GetByIdAsync(alice.Id, expenseId);

        Assert.StartsWith("https://s3.test/receipts/", dto.Url);
        Assert.True(expense.HasReceipt);
    }

    [Fact]
    public async Task Delete_RemovesObjectThenClearsDb()
    {
        var (db, alice, _, _, expenseId) = await SetupAsync();
        using var _db = db;
        var storage = NewStorage();
        var service = Create(db, storage);
        await service.UploadAsync(alice.Id, expenseId, Jpeg());
        var key = (await db.Expenses.SingleAsync()).ReceiptKey!;

        await service.DeleteAsync(alice.Id, expenseId);

        storage.Verify(s => s.DeleteAsync(key, It.IsAny<CancellationToken>()), Times.Once);
        var saved = await db.Expenses.SingleAsync();
        Assert.Null(saved.ReceiptKey);
        Assert.Null(saved.ReceiptContentType);
        Assert.Null(saved.ReceiptFileName);
        await Assert.ThrowsAsync<NotFoundException>(() => service.GetAsync(alice.Id, expenseId));
    }

    [Fact]
    public async Task Delete_StorageFailure_Gives503_AndKeepsDbState()
    {
        var (db, alice, _, _, expenseId) = await SetupAsync();
        using var _db = db;
        var storage = NewStorage();
        var service = Create(db, storage);
        await service.UploadAsync(alice.Id, expenseId, Jpeg());
        storage.Setup(s => s.DeleteAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new StorageUnavailableException("down"));
        db.SaveCalls = 0;

        await Assert.ThrowsAsync<StorageUnavailableException>(() => service.DeleteAsync(alice.Id, expenseId));

        Assert.Equal(0, db.SaveCalls);
        Assert.NotNull((await db.Expenses.SingleAsync()).ReceiptKey);
    }

    [Fact]
    public async Task Delete_WithoutReceipt_Gives404()
    {
        var (db, alice, _, _, expenseId) = await SetupAsync();
        using var _db = db;

        await Assert.ThrowsAsync<NotFoundException>(() =>
            Create(db, NewStorage()).DeleteAsync(alice.Id, expenseId));
    }
}
