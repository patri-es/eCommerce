using System.Security.Claims;
using eCommerce.Application.Identity;
using eCommerce.Application.Identity.DTOs;
using eCommerce.Application.Identity.Results;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace eCommerce.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthenticationController(AuthenticationUseCases authenticationUseCases) : ControllerBase
{
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login(LoginRequestDTO request)
    {
        AuthenticationResult result = await authenticationUseCases.SignInAsync(
            request.Email,
            request.Password);

        return result switch
        {
            AuthenticationResult.InvalidCredentials => Problem(
                title: "Authentication failed",
                detail: "The email or password is incorrect.",
                statusCode: StatusCodes.Status401Unauthorized),

            AuthenticationResult.LockedOut => Problem (
                title: "Account locked",
                detail: "Your account is temporarily locked. Please try again later.",
                statusCode: StatusCodes.Status423Locked
            ),
            AuthenticationResult.NotAllowed => Problem
            (
                title: "Email confirmation required",
                detail: "You must confirm your email address before signing in.",
                statusCode: StatusCodes.Status403Forbidden
            ),
            
            AuthenticationResult.RequiresTwoFactor => Problem(
                title: "Two-factor authentication required",
                detail: "Additional authentication is required.",
                statusCode: StatusCodes.Status409Conflict
            ),
            
            _ => Problem(statusCode: StatusCodes.Status500InternalServerError)
        };
    }

    [HttpGet("current-user")]
    [Authorize]
    public IActionResult GetCurrentUser()
    {
        AuthenticatedUserDTO currentUser = new(
            Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!),
            User.FindFirstValue(ClaimTypes.Name)!,
            User.FindFirstValue(ClaimTypes.Email)!);

        return Ok(currentUser);
    }

    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> Logout()
    {
        await authenticationUseCases.SignOutAsync();

        return NoContent();
    }
}