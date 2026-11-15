using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Splitwise.Api.Extensions;
using Splitwise.BLL.Dtos;
using Splitwise.BLL.Interfaces;

namespace Splitwise.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/groups/{groupId:int}")]
public class BalancesController(IBalanceService balances, ISettlementService settlements) : ControllerBase
{
    [HttpGet("balances")]
    public async Task<ActionResult<GroupBalancesDto>> GetBalances(int groupId) =>
        Ok(await balances.GetBalancesAsync(User.GetUserId(), groupId));

    [HttpPost("settlements")]
    public async Task<ActionResult<SettlementDto>> Settle(int groupId, CreateSettlementDto dto)
    {
        var settlement = await settlements.CreateAsync(User.GetUserId(), groupId, dto);
        return StatusCode(StatusCodes.Status201Created, settlement);
    }
}
