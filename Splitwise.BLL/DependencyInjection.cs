using Amazon.S3;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Splitwise.BLL.Interfaces;
using Splitwise.BLL.Services;
using Splitwise.BLL.Validators;

namespace Splitwise.BLL;

public static class DependencyInjection
{
    public static IServiceCollection AddBusinessLogic(this IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddMemoryCache();

        // Типізований HttpClient для НБУ + таймаут і повтори (стандартний resilience handler)
        services.AddHttpClient<IExchangeRateProvider, NbuExchangeRateProvider>()
            .AddStandardResilienceHandler();

        // S3-клієнт створюється ліниво (без ключів застосунок стартує, а виклик дає 503)
        services.AddSingleton(sp =>
        {
            var storageOptions = sp.GetRequiredService<IOptions<StorageOptions>>();
            return new Lazy<IAmazonS3>(() => S3ClientFactory.Create(storageOptions.Value));
        });
        services.AddScoped<IFileStorageService, S3FileStorageService>();

        services.AddScoped<IGroupService, GroupService>();
        services.AddScoped<IExpenseService, ExpenseService>();
        services.AddScoped<IReceiptService, ReceiptService>();
        services.AddScoped<ISettlementService, SettlementService>();
        services.AddScoped<IBalanceService, BalanceService>();

        services.AddValidatorsFromAssemblyContaining<CreateGroupDtoValidator>();
        return services;
    }
}
