using BookExchange.Api.Dtos;
using BookExchange.Api.Models;
using BookExchange.Api.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace BookExchange.Api.Controllers;

[ApiController]
[Route("api/auth")]
[EnableRateLimiting("AuthVerify")]
public class AuthController : ControllerBase
{
    private readonly UserManager<ApplicationUser> _users;
    private readonly TokenService _tokens;
    private readonly EmailVerificationService _verification;

    public AuthController(
        UserManager<ApplicationUser> users,
        TokenService tokens,
        EmailVerificationService verification)
    {
        _users = users;
        _tokens = tokens;
        _verification = verification;
    }

    /// <summary>Реєстрація нового користувача з підтвердженням пошти (202 + Challenge).</summary>
    [HttpPost("register-with-verification")]
    public async Task<ActionResult<ChallengeResponse>> RegisterWithVerification(RegisterDto dto, CancellationToken ct)
    {
        var email = dto.Email.Trim();
        var name = dto.Name.Trim();
        var existing = await _users.FindByEmailAsync(email);

        if (existing is not null)
        {
            if (existing.EmailConfirmed)
                return BadRequest(new { message = "Не вдалося завершити реєстрацію. Якщо акаунт уже існує, спробуйте увійти." });

            foreach (var validator in _users.PasswordValidators)
            {
                var check = await validator.ValidateAsync(_users, existing, dto.Password);
                if (!check.Succeeded)
                    return BadRequest(new { message = string.Join(" ", check.Errors.Select(e => e.Description)) });
            }

            existing.DisplayName = name;
            existing.PasswordHash = _users.PasswordHasher.HashPassword(existing, dto.Password);
            existing.SecurityStamp = Guid.NewGuid().ToString();
            var update = await _users.UpdateAsync(existing);
            if (!update.Succeeded)
                return BadRequest(new { message = string.Join(" ", update.Errors.Select(e => e.Description)) });

            try
            {
                var (challenge, status, error) = await _verification.CreateAndSendAsync(existing, ct: ct);
                if (error is not null) return StatusCode(status, new { message = error });
                return StatusCode(StatusCodes.Status202Accepted, challenge);
            }
            catch
            {
                return StatusCode(StatusCodes.Status503ServiceUnavailable,
                    new { message = "Не вдалося надіслати лист підтвердження. Спробуйте пізніше." });
            }
        }

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            DisplayName = name,
            EmailConfirmed = false
        };

        var result = await _users.CreateAsync(user, dto.Password);
        if (!result.Succeeded)
            return BadRequest(new { message = string.Join(" ", result.Errors.Select(e => e.Description)) });

        try
        {
            var (challenge, status, error) = await _verification.CreateAndSendAsync(user, ct: ct);
            if (error is not null) return StatusCode(status, new { message = error });
            return StatusCode(StatusCodes.Status202Accepted, challenge);
        }
        catch
        {
            await _users.DeleteAsync(user);
            return StatusCode(StatusCodes.Status503ServiceUnavailable,
                new { message = "Не вдалося надіслати лист підтвердження. Спробуйте пізніше." });
        }
    }

    /// <summary>Старий маршрут реєстрації також вимагає підтвердження пошти й не видає токен до нього.</summary>
    [HttpPost("register")]
    public Task<ActionResult<ChallengeResponse>> Register(RegisterDto dto, CancellationToken ct) =>
        RegisterWithVerification(dto, ct);

    /// <summary>Підтвердження електронної пошти за 6-значним кодом.</summary>
    [HttpPost("verify-email")]
    public async Task<ActionResult<AuthResponse>> VerifyEmail(VerifyEmailDto dto, CancellationToken ct)
    {
        var (user, status, error) = await _verification.VerifyAsync(dto.ChallengeId.Trim(), dto.Code.Trim(), ct);
        if (error is not null || user is null)
            return StatusCode(status, new { message = error ?? "Помилка підтвердження." });

        return Ok(Build(user));
    }

    /// <summary>Повторне надсилання коду підтвердження.</summary>
    [HttpPost("resend-code")]
    public async Task<ActionResult<ChallengeResponse>> ResendCode(ResendCodeDto dto, CancellationToken ct)
    {
        try
        {
            var (challenge, status, error) = await _verification.ResendAsync(dto.ChallengeId.Trim(), ct);
            if (error is not null || challenge is null)
                return StatusCode(status, new { message = error ?? "Не вдалося надіслати код." });

            return Ok(challenge);
        }
        catch
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable,
                new { message = "Не вдалося надіслати лист підтвердження. Спробуйте пізніше." });
        }
    }

    /// <summary>Вхід за email і паролем. Для непідтвердженої пошти повертає 403 + Challenge.</summary>
    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login(LoginDto dto, CancellationToken ct)
    {
        var invalid = Unauthorized(new { message = "Невірна електронна пошта або пароль." });

        var user = await _users.FindByEmailAsync(dto.Email.Trim());
        if (user is null) return invalid;

        if (await _users.IsLockedOutAsync(user))
            return StatusCode(StatusCodes.Status429TooManyRequests, new { message = "Забагато невдалих спроб. Спробуйте пізніше." });

        if (!await _users.CheckPasswordAsync(user, dto.Password))
        {
            await _users.AccessFailedAsync(user);
            return invalid;
        }

        await _users.ResetAccessFailedCountAsync(user);

        if (!user.EmailConfirmed)
        {
            try
            {
                var (challenge, status, error) = await _verification.CreateAndSendAsync(user, ct: ct);
                if (error is not null) return StatusCode(status, new { message = error });
                return StatusCode(StatusCodes.Status403Forbidden, challenge);
            }
            catch
            {
                return StatusCode(StatusCodes.Status503ServiceUnavailable,
                    new { message = "Не вдалося надіслати лист підтвердження. Спробуйте пізніше." });
            }
        }

        return Ok(Build(user));
    }

    private AuthResponse Build(ApplicationUser user) => new()
    {
        User = new UserDto { Id = user.Id, Name = user.DisplayName, Email = user.Email ?? "" },
        Token = _tokens.Create(user)
    };
}