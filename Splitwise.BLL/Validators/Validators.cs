using FluentValidation;
using Splitwise.BLL.Dtos;

namespace Splitwise.BLL.Validators;

public class CreateGroupDtoValidator : AbstractValidator<CreateGroupDto>
{
    public CreateGroupDtoValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Currency!).Matches("^[A-Za-z]{3}$")
            .WithMessage("Currency must be a 3-letter ISO 4217 code.")
            .When(x => x.Currency != null);
    }
}

public class AddMemberDtoValidator : AbstractValidator<AddMemberDto>
{
    public AddMemberDtoValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
    }
}

public class CreateExpenseDtoValidator : AbstractValidator<CreateExpenseDto>
{
    public CreateExpenseDtoValidator()
    {
        RuleFor(x => x.Description).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Amount).GreaterThan(0).PrecisionScale(18, 2, false)
            .WithMessage("Amount must be positive and have at most 2 decimal places.");
        RuleForEach(x => x.ParticipantUserIds).NotEmpty()
            .When(x => x.ParticipantUserIds != null);
        RuleFor(x => x.Currency!).Matches("^[A-Za-z]{3}$")
            .WithMessage("Currency must be a 3-letter ISO 4217 code.")
            .When(x => x.Currency != null);
        RuleFor(x => x.Date).Must(d => d != default(DateOnly))
            .WithMessage("Date is not valid.")
            .When(x => x.Date.HasValue);
    }
}

public class CreateSettlementDtoValidator : AbstractValidator<CreateSettlementDto>
{
    public CreateSettlementDtoValidator()
    {
        RuleFor(x => x.ToUserId).NotEmpty();
        RuleFor(x => x.Amount).GreaterThan(0).PrecisionScale(18, 2, false)
            .WithMessage("Amount must be positive and have at most 2 decimal places.");
    }
}
