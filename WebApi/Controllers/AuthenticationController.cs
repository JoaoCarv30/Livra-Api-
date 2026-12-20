using Application.Services;
using Domain.Entities;
using Infra.CrossCutting.Models.Authentications;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace WebApi.Controllers;

[ApiController, Route("api/[controller]"), EnableRateLimiting("auth")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class AuthenticationController(AuthenticationAppService auth, SignInManager<User> signIn,
    UserManager<User> users, IAntiforgery antiforgery) : ControllerBase
{
    [HttpGet("csrf")]
    public IActionResult Csrf() => Ok(new { token = antiforgery.GetAndStoreTokens(HttpContext).RequestToken });

    [Authorize, HttpGet("me")]
    public IActionResult Me() => Ok(new SessionDto
    {
        Claims = User.Claims.Where(c => c.Type != users.Options.ClaimsIdentity.SecurityStampClaimType)
            .Select(c => new SessionClaimDto { Type = c.Type, Value = c.Value }).ToList()
    });

    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterDto dto) =>
        await auth.Register(dto) ? Accepted() : BadRequest();

    [HttpPost("confirm")]
    public async Task<IActionResult> Confirm(ConfirmDto dto) =>
        await auth.Confirm(dto.Email, dto.Code) ? NoContent() : BadRequest();

    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginDto dto)
    {
        var result = await auth.Login(dto);
        if (result.RequiresTwoFactor)
            return Ok(new AuthenticationDto { Is2FactorRequired = true, Providers = ["Authenticator"] });
        return result.Succeeded ? Ok(new AuthenticationDto()) : Unauthorized();
    }

    [Authorize, HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await signIn.SignOutAsync();
        return NoContent();
    }

    [HttpPost("forgotPassword")]
    public async Task<IActionResult> ForgotPassword(EmailDto dto)
    {
        await auth.SendCode(dto.Email, confirmation: false);
        return Accepted();
    }

    [HttpPost("resendConfirmationEmail")]
    public async Task<IActionResult> Resend(EmailDto dto)
    {
        await auth.SendCode(dto.Email, confirmation: true);
        return Accepted();
    }

    [HttpPost("resetPassword")]
    public async Task<IActionResult> Reset(ResetPasswordDto dto) =>
        await auth.Reset(dto) ? NoContent() : BadRequest();

    [Authorize, HttpPost("changePassword")]
    public async Task<IActionResult> Change(ChangePasswordDto dto) =>
        await users.GetUserAsync(User) is { } user && await auth.ChangePassword(user, dto)
            ? NoContent() : BadRequest();

    [Authorize, HttpPost("setup")]
    public async Task<IActionResult> Setup() =>
        await users.GetUserAsync(User) is { } user && await auth.Setup(user) is { } key
            ? Ok(new { key }) : BadRequest();

    [Authorize, HttpPost("enable")]
    public async Task<IActionResult> Enable(CodeDto dto) =>
        await users.GetUserAsync(User) is { } user && await auth.Enable(user, dto.Code) is { } codes
            ? Ok(codes) : BadRequest();
}
