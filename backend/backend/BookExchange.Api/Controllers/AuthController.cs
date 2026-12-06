using BookExchange.Api.Dtos;
using BookExchange.Api.Models;
using BookExchange.Api.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace BookExchange.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly UserManager<ApplicationUser> _users;
    private readonly TokenService _tokens;

    public AuthController(UserManager<ApplicationUser> users, TokenService tokens)
    {
        _users = users;
        _tokens = tokens;
    }

    /// <summary>Реєстрація нового користувача. Одразу повертає токен.</summary>
    [HttpPost("register")]
    public async Task<ActionResult<AuthResponse>> Register(RegisterDto dto)
    {
        var email = dto.Email.Trim();
        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            DisplayName = dto.Name.Trim()
        };

        var result = await _users.CreateAsync(user, dto.Password);
        if (!result.Succeeded)
            return BadRequest(new { message = string.Join(" ", result.Errors.Select(e => e.Description)) });

        return Ok(Build(user));
    }

    /// <summary>Вхід за email і паролем.</summary>
    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login(LoginDto dto)
    {
        var invalid = Unauthorized(new { message = "Невірна електронна пошта або пароль." });

        var user = await _users.FindByEmailAsync(dto.Email.Trim());
        if (user is null) return invalid;

        if (await _users.IsLockedOutAsync(user))
            return StatusCode(429, new { message = "Забагато невдалих спроб. Спробуйте пізніше." });

        if (!await _users.CheckPasswordAsync(user, dto.Password))
        {
            await _users.AccessFailedAsync(user);
            return invalid;
        }

        await _users.ResetAccessFailedCountAsync(user);
        return Ok(Build(user));
    }

    private AuthResponse Build(ApplicationUser user) => new()
    {
        User = new UserDto { Id = user.Id, Name = user.DisplayName, Email = user.Email ?? "" },
        Token = _tokens.Create(user)
    };
}
