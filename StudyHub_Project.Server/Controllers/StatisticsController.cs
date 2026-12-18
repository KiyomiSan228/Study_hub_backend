using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudyHub_Project.Server.DTOs;
using StudyHub_Project.Server.Extensions;
using StudyHub_Project.Server.Services;

namespace StudyHub_Project.Server.Controllers;

[ApiController, Authorize, Route("api/statistics")]
public class StatisticsController(StatisticsService statistics) : ControllerBase
{
    [HttpGet]
    public StatisticsResponse Get(string period = "week", DateOnly? from = null, DateOnly? to = null) =>
        statistics.Calculate(User.GetRequiredUserId(), period, from, to);
}
