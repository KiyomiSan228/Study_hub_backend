using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudyHub_Project.Server.DTOs;
using StudyHub_Project.Server.Data;
using StudyHub_Project.Server.Extensions;
using StudyHub_Project.Server.Services;

namespace StudyHub_Project.Server.Controllers;

[ApiController, Authorize, Route("api/rooms")]
public class RoomsController(RoomService rooms) : ControllerBase
{
    private Guid UserId => User.GetRequiredUserId();

    [HttpGet]
    public RoomCatalog Search(string? query, string? category, bool available = false, string sort = "newest", int page = 1) =>
        rooms.Search(UserId, query, category, available, sort, page);

    [HttpPost]
    public RoomView Create(RoomInput input) => rooms.Create(UserId, input);

    [HttpGet("current")]
    public CurrentRoom Current() => rooms.Current(UserId);

    [HttpGet("{id:long}")]
    public RoomView Preview(long id) => rooms.View(UserId, id);

    [HttpPost("open")]
    public RoomView Open(RoomLink input) => rooms.OpenLink(UserId, input.Url);

    [HttpPost("{id:long}/join")]
    public RoomView Join(long id, [FromQuery] long? previousMembershipId, [FromBody] RoomAccess? access) =>
        rooms.Join(UserId, id, previousMembershipId, access);

    [HttpPost("{id:long}/leave")]
    public IActionResult Leave(long id)
    {
        rooms.Leave(UserId, id);
        return NoContent();
    }

    [HttpPut("{id:long}")]
    public RoomView Update(long id, RoomSettings input) => rooms.Update(UserId, id, input);

    [HttpPost("{id:long}/owner/{target:guid}")]
    public IActionResult Transfer(long id, Guid target)
    {
        rooms.Moderate(UserId, id, target, exclude: false);
        return NoContent();
    }

    [HttpDelete("{id:long}/members/{target:guid}")]
    public IActionResult Exclude(long id, Guid target)
    {
        rooms.Moderate(UserId, id, target, exclude: true);
        return NoContent();
    }

    [HttpPost("{id:long}/messages")]
    public RoomMessage Send(long id, MessageInput input) => rooms.Send(UserId, id, input.Text);

    [HttpPost("invite/{friend:guid}")]
    public Invitation Invite(Guid friend) => rooms.Invite(UserId, friend);

    [HttpGet("invitations")]
    public List<RoomInvitation> Invitations() => rooms.Invitations(UserId);

    [HttpPost("invitations/{id:long}/open")]
    public RoomView ViewInvitation(long id) => rooms.OpenInvitation(UserId, id);

    [HttpDelete("invitations/{id:long}")]
    public IActionResult Decline(long id)
    {
        rooms.Decline(UserId, id);
        return Ok(new { declined = true });
    }
}
