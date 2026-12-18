using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudyHub_Project.Server.DTOs.Tasks;
using StudyHub_Project.Server.Extensions;
using StudyHub_Project.Server.Models;
using StudyHub_Project.Server.Services;

namespace StudyHub_Project.Server.Controllers;

[ApiController, Authorize, Route("api/tasks")]
public class TasksController(TaskService tasks) : ControllerBase
{
    private Guid UserId => User.GetRequiredUserId();

    [HttpGet]
    public IReadOnlyList<StudyTask> Get(DateOnly? date, StudyTaskStatus? status,
        TaskDifficulty? difficulty, string? range, string? sort) =>
        tasks.List(UserId, date, status, difficulty, range, sort);

    [HttpPost]
    public ActionResult<StudyTask> Create(CreateTaskRequest request) =>
        StatusCode(201, tasks.Create(UserId, request));

    [HttpPut("{id:long}")]
    public StudyTask Update(long id, UpdateTaskRequest request) =>
        tasks.Update(UserId, id, request);

    [HttpDelete("{id:long}")]
    public IActionResult Delete(long id)
    {
        tasks.Delete(UserId, id);
        return NoContent();
    }

    [HttpPost("{id:long}/complete")]
    public CompleteTaskResponse Complete(long id) => tasks.Complete(UserId, id);

    [HttpPost("{id:long}/fail")]
    public StudyTask Fail(long id) => tasks.Fail(UserId, id);
}
