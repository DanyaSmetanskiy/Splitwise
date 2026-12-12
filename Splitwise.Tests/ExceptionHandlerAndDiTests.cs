using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Splitwise.Api.Middleware;
using Splitwise.BLL;
using Splitwise.BLL.Exceptions;
using Splitwise.BLL.Interfaces;
using Splitwise.BLL.Services;
using Splitwise.DAL;

namespace Splitwise.Tests;

public class ExceptionHandlerAndDiTests
{
    private static async Task<int> StatusFor(Exception ex)
    {
        var context = new DefaultHttpContext
        {
            RequestServices = new ServiceCollection().BuildServiceProvider()
        };
        context.Response.Body = new MemoryStream();

        var handled = await new GlobalExceptionHandler(NullLogger<GlobalExceptionHandler>.Instance)
            .TryHandleAsync(context, ex, CancellationToken.None);

        Assert.True(handled);
        return context.Response.StatusCode;
    }

    [Fact]
    public async Task Forbidden_Gives403() =>
        Assert.Equal(403, await StatusFor(new ForbiddenException("no")));

    [Fact]
    public async Task StorageUnavailable_Gives503() =>
        Assert.Equal(503, await StatusFor(new StorageUnavailableException("down")));

    [Fact]
    public async Task RequestTooLarge_Gives413() =>
        Assert.Equal(413, await StatusFor(new BadHttpRequestException("too big", 413)));

    [Fact]
    public async Task InvalidData_FormLimitExceeded_Gives413() =>
        Assert.Equal(413, await StatusFor(new InvalidDataException("Multipart body length limit exceeded")));

    [Fact]
    public async Task UnknownError_Gives500() =>
        Assert.Equal(500, await StatusFor(new Exception("boom")));

    [Fact]
    public async Task App_CanResolveReceiptService_WithoutS3Secrets()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<AppDbContext>(o => o.UseInMemoryDatabase(Guid.NewGuid().ToString()));
        services.Configure<StorageOptions>(_ => { });   // порожні ключі
        services.AddBusinessLogic();

        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        var receipts = scope.ServiceProvider.GetRequiredService<IReceiptService>();
        Assert.NotNull(receipts);

        // а звернення до сховища без ключів дає 503, а не падіння
        var storage = scope.ServiceProvider.GetRequiredService<IFileStorageService>();
        await Assert.ThrowsAsync<StorageUnavailableException>(() => storage.DeleteAsync("k"));
    }
}
