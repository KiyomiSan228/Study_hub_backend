using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudyHub_Project.Server.DTOs;
using StudyHub_Project.Server.Extensions;
using StudyHub_Project.Server.Services;

namespace StudyHub_Project.Server.Controllers;

[ApiController, Authorize, Route("api/friends")]
public class FriendsController(FriendService friends) : ControllerBase
{
    private Guid UserId => User.GetRequiredUserId();

    [HttpGet]
    public FriendLists Lists() => friends.Lists(UserId);

    [HttpGet("search")]
    public FriendCard Search([FromQuery] string? username) => friends.Search(UserId, username);

    [HttpGet("{id:guid}")]
    public FriendCard Card(Guid id) => friends.Card(UserId, id);

    [HttpPost("requests/{id:guid}")]
    public FriendCard Send(Guid id) => friends.Request(UserId, id);

    [HttpPost("requests/{id:guid}/accept")]
    public FriendCard Accept(Guid id) => friends.Accept(UserId, id);

    // Для отправителя это отмена, для получателя — отклонение запроса.
    [HttpDelete("requests/{id:guid}")]
    public IActionResult CancelOrDecline(Guid id)
    {
        friends.Remove(UserId, id, false);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public IActionResult Remove(Guid id)
    {
        friends.Remove(UserId, id, true);
        return NoContent();
    }
}
