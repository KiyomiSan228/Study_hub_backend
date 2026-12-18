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

    [HttpGet("{id:guid}")]
    public RoomView Preview(Guid id) => rooms.View(UserId, id);

    [HttpPost("open")]
    public RoomView Open(RoomLink input) => rooms.OpenLink(UserId, input.Url);

    [HttpPost("{id:guid}/join")]
    public RoomView Join(Guid id, [FromQuery] Guid? previousMembershipId, [FromBody] RoomAccess? access) =>
        rooms.Join(UserId, id, previousMembershipId, access);

    [HttpPost("{id:guid}/leave")]
    public IActionResult Leave(Guid id)
    {
        rooms.Leave(UserId, id);
        return NoContent();
    }

    [HttpPut("{id:guid}")]
    public RoomView Update(Guid id, RoomSettings input) => rooms.Update(UserId, id, input);

    [HttpPost("{id:guid}/owner/{target:guid}")]
    public IActionResult Transfer(Guid id, Guid target)
    {
        rooms.Moderate(UserId, id, target, exclude: false);
        return NoContent();
    }

    [HttpDelete("{id:guid}/members/{target:guid}")]
    public IActionResult Exclude(Guid id, Guid target)
    {
        rooms.Moderate(UserId, id, target, exclude: true);
        return NoContent();
    }

    [HttpPost("{id:guid}/messages")]
    public RoomMessage Send(Guid id, MessageInput input) => rooms.Send(UserId, id, input.Text);

    [HttpPost("invite/{friend:guid}")]
    public Invitation Invite(Guid friend) => rooms.Invite(UserId, friend);

    [HttpGet("invitations")]
    public List<RoomInvitation> Invitations() => rooms.Invitations(UserId);

    [HttpPost("invitations/{id:guid}/open")]
    public RoomView ViewInvitation(Guid id) => rooms.OpenInvitation(UserId, id);

    [HttpDelete("invitations/{id:guid}")]
    public IActionResult Decline(Guid id)
    {
        rooms.Decline(UserId, id);
        return Ok(new { declined = true });
    }
}
