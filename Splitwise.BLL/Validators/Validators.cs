using FluentValidation;
using Splitwise.BLL.Dtos;

namespace Splitwise.BLL.Validators;

public class CreateGroupDtoValidator : AbstractValidator<CreateGroupDto>
{
    public CreateGroupDtoValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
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
