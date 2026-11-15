using FluentValidation;
using Microsoft.AspNetCore.Mvc.Filters;
using Splitwise.BLL.Exceptions;

namespace Splitwise.Api.Filters;

// Перед кожним екшеном перевіряє всі аргументи (DTO), для яких є FluentValidation-валідатор.
// Якщо є помилки -> кидає RequestValidationException -> GlobalExceptionHandler поверне 400.
public class ValidationFilter(IServiceProvider serviceProvider) : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var errors = new Dictionary<string, string[]>();

        foreach (var argument in context.ActionArguments.Values)
        {
            if (argument is null) continue;

            var validatorType = typeof(IValidator<>).MakeGenericType(argument.GetType());
            if (serviceProvider.GetService(validatorType) is not IValidator validator) continue;

            var result = await validator.ValidateAsync(new ValidationContext<object>(argument));
            foreach (var group in result.Errors.GroupBy(e => e.PropertyName))
                errors[group.Key] = group.Select(e => e.ErrorMessage).ToArray();
        }

        if (errors.Count > 0)
            throw new RequestValidationException(errors);

        await next();
    }
}
