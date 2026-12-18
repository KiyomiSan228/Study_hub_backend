using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudyHub_Project.Server.DTOs.Auth;
using StudyHub_Project.Server.Extensions;
using StudyHub_Project.Server.Services;

namespace StudyHub_Project.Server.Controllers;

[ApiController, Authorize, Route("api/auth")]
public class AuthController(AuthService auth) : ControllerBase
{
    [AllowAnonymous, HttpPost("register")]
    public AuthResponse Register(RegisterRequest request) => auth.Register(request);

    [AllowAnonymous, HttpPost("login")]
    public ActionResult<AuthResponse> Login(LoginRequest request)
    {
        var result = auth.Login(request, out var locked);
        if (locked) return StatusCode(423, new { message = "Слишком много попыток, попробуйте через 15 минут" });
        if (result == null) return BadRequest(new { message = "Неправильные данные для входа" });
        return result;
    }

    [HttpGet("me")]
    public UserResponse Me() => auth.GetCurrentUser(User.GetRequiredUserId());

    [HttpPost("logout")]
    public IActionResult Logout()
    {
        auth.Logout(User.GetRequiredUserId(), User.FindFirst("token_hash")!.Value);
        return NoContent();
    }

    [HttpPost("logout/retry")]
    public IActionResult Retry(RetryLogoutRequest request)
    {
        auth.RetryLogout(User.GetRequiredUserId(), request);
        return NoContent();
    }
}
