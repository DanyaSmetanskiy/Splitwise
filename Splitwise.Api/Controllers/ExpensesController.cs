using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Splitwise.Api.Extensions;
using Splitwise.BLL.Dtos;
using Splitwise.BLL.Interfaces;

namespace Splitwise.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/groups/{groupId:int}/expenses")]
public class ExpensesController(IExpenseService expenses) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<ExpenseDto>>> GetAll(int groupId) =>
        Ok(await expenses.GetByGroupAsync(User.GetUserId(), groupId));

    [HttpPost]
    public async Task<ActionResult<ExpenseDto>> Create(int groupId, CreateExpenseDto dto)
    {
        var expense = await expenses.CreateAsync(User.GetUserId(), groupId, dto);
        return StatusCode(StatusCodes.Status201Created, expense);
    }
}
