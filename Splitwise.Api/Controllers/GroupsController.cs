using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Splitwise.Api.Extensions;
using Splitwise.BLL.Dtos;
using Splitwise.BLL.Interfaces;

namespace Splitwise.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/groups")]
public class GroupsController(IGroupService groups) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<GroupDto>>> GetMine() =>
        Ok(await groups.GetMyGroupsAsync(User.GetUserId()));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<GroupDto>> GetById(int id) =>
        Ok(await groups.GetByIdAsync(User.GetUserId(), id));

    [HttpPost]
    public async Task<ActionResult<GroupDto>> Create(CreateGroupDto dto)
    {
        var group = await groups.CreateAsync(User.GetUserId(), dto);
        return CreatedAtAction(nameof(GetById), new { id = group.Id }, group);
    }

    [HttpPost("{id:int}/members")]
    public async Task<ActionResult<GroupDto>> AddMember(int id, AddMemberDto dto) =>
        Ok(await groups.AddMemberAsync(User.GetUserId(), id, dto));
}
