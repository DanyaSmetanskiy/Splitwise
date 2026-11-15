using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Splitwise.BLL.Interfaces;
using Splitwise.BLL.Services;
using Splitwise.BLL.Validators;

namespace Splitwise.BLL;

public static class DependencyInjection
{
    public static IServiceCollection AddBusinessLogic(this IServiceCollection services)
    {
        services.AddScoped<IGroupService, GroupService>();
        services.AddScoped<IExpenseService, ExpenseService>();
        services.AddScoped<ISettlementService, SettlementService>();
        services.AddScoped<IBalanceService, BalanceService>();

        services.AddValidatorsFromAssemblyContaining<CreateGroupDtoValidator>();
        return services;
    }
}
