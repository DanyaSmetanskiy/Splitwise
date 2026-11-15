using Splitwise.BLL.Dtos;
using Splitwise.BLL.Validators;

namespace Splitwise.Tests;

public class ValidatorTests
{
    [Theory]
    [InlineData("", false)]
    [InlineData("   ", false)]
    [InlineData("Trip", true)]
    public void CreateGroup_NameRules(string name, bool expected) =>
        Assert.Equal(expected, new CreateGroupDtoValidator().Validate(new CreateGroupDto(name)).IsValid);

    [Fact]
    public void CreateGroup_TooLongName_Invalid() =>
        Assert.False(new CreateGroupDtoValidator().Validate(new CreateGroupDto(new string('x', 101))).IsValid);

    [Theory]
    [InlineData("not-an-email", false)]
    [InlineData("bob@test.com", true)]
    public void AddMember_EmailRules(string email, bool expected) =>
        Assert.Equal(expected, new AddMemberDtoValidator().Validate(new AddMemberDto(email)).IsValid);

    [Theory]
    [InlineData(0, false)]
    [InlineData(-5, false)]
    [InlineData(10.123, false)]
    [InlineData(10.12, true)]
    public void CreateExpense_AmountRules(double amount, bool expected)
    {
        var dto = new CreateExpenseDto("Dinner", (decimal)amount, null);
        Assert.Equal(expected, new CreateExpenseDtoValidator().Validate(dto).IsValid);
    }

    [Fact]
    public void CreateExpense_EmptyDescription_Invalid() =>
        Assert.False(new CreateExpenseDtoValidator().Validate(new CreateExpenseDto("", 10m, null)).IsValid);

    [Fact]
    public void CreateSettlement_ZeroAmount_Invalid() =>
        Assert.False(new CreateSettlementDtoValidator().Validate(new CreateSettlementDto("user", 0m)).IsValid);
}
