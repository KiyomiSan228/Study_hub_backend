using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudyHub_Project.Server.DTOs.Focus;
using StudyHub_Project.Server.Extensions;
using StudyHub_Project.Server.Models;
using StudyHub_Project.Server.Services;

namespace StudyHub_Project.Server.Controllers;

[ApiController, Authorize, Route("api/focus/sessions")]
public class FocusController(FocusService focus) : ControllerBase
{
    private Guid UserId => User.GetRequiredUserId();

    [HttpGet]
    public IReadOnlyList<FocusSession> GetSessions() => focus.GetAll(UserId);

    // Если браузер был закрыт, по сохранённому id можно получить и итог уже закончившейся сессии.
    [HttpGet("{id:long}")]
    public FocusSession Get(long id) => focus.Get(UserId, id);

    [HttpGet("active")]
    public ActionResult<FocusSession> Active() =>
        focus.Active(UserId) is { } session ? Ok(session) : NoContent();

    [HttpPost]
    public ActionResult<FocusSession> Start(StartFocusRequest request) =>
        StatusCode(201, focus.Start(UserId, request));

    [HttpPost("{id:long}/pause")]
    public FocusSession Pause(long id) => focus.SetPaused(UserId, id, true);

    [HttpPost("{id:long}/resume")]
    public FocusSession Resume(long id) => focus.SetPaused(UserId, id, false);

    [HttpPost("{id:long}/finish")]
    public FocusSession Finish(long id, FinishFocusRequest request) => focus.Finish(UserId, id, request);
}
