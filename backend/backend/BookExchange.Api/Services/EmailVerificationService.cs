using System.Security.Cryptography;
using System.Text;
using BookExchange.Api.Data;
using BookExchange.Api.Dtos;
using BookExchange.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace BookExchange.Api.Services;

public class EmailVerificationService
{
    private static readonly TimeSpan CodeLifetime = TimeSpan.FromMinutes(10);
    private static readonly TimeSpan ResendCooldown = TimeSpan.FromSeconds(60);
    private const int MaxVerifyAttempts = 5;
    private const int MaxResendCount = 5;

    private readonly AppDbContext _db;
    private readonly IEmailSender _emailSender;
    private readonly byte[] _hashKey;

    public EmailVerificationService(AppDbContext db, IEmailSender emailSender, IConfiguration config)
    {
        _db = db;
        _emailSender = emailSender;

        var secret = config["Email:HashSecret"];
        if (string.IsNullOrWhiteSpace(secret))
            secret = config["Jwt:Key"]!;

        _hashKey = Encoding.UTF8.GetBytes(secret);
    }

    public async Task<(ChallengeResponse? Challenge, int StatusCode, string? Error)> CreateAndSendAsync(
        ApplicationUser user,
        int resendCount = 0,
        CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        var email = (user.Email ?? "").Trim();

        var recent = await _db.EmailVerificationChallenges
            .Where(c => c.UserId == user.Id && !c.IsUsed && c.ExpiresAt > now)
            .OrderByDescending(c => c.CreatedAt)
            .FirstOrDefaultAsync(ct);

        if (recent is not null && recent.ResendAt > now)
        {
            if (resendCount > 0)
                return (null, StatusCodes.Status429TooManyRequests, "Зачекайте перед повторним надсиланням.");

            return (ToDto(recent), StatusCodes.Status200OK, null);
        }

        var oldActive = await _db.EmailVerificationChallenges
            .Where(c => c.UserId == user.Id && !c.IsUsed)
            .ToListAsync(ct);
        foreach (var old in oldActive)
            old.IsUsed = true;

        var code = GenerateCode();
        var challengeId = Guid.NewGuid().ToString("N");
        var challenge = new EmailVerificationChallenge
        {
            Id = challengeId,
            UserId = user.Id,
            Email = email,
            CodeHash = HashCode(challengeId, email, code),
            CreatedAt = now,
            ExpiresAt = now.Add(CodeLifetime),
            ResendAt = now.Add(ResendCooldown),
            Attempts = 0,
            ResendCount = resendCount,
            IsUsed = false
        };

        _db.EmailVerificationChallenges.Add(challenge);
        await _db.SaveChangesAsync(ct);

        try
        {
            await _emailSender.SendVerificationCodeAsync(email, user.DisplayName, code, ct);
        }
        catch
        {
            _db.EmailVerificationChallenges.Remove(challenge);
            await _db.SaveChangesAsync(ct);
            throw;
        }

        return (ToDto(challenge), StatusCodes.Status200OK, null);
    }

    public async Task<(ChallengeResponse? Challenge, int StatusCode, string? Error)> ResendAsync(
        string challengeId,
        CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        var current = await _db.EmailVerificationChallenges
            .Include(c => c.User)
            .FirstOrDefaultAsync(c => c.Id == challengeId, ct);

        if (current is null || current.IsUsed)
            return (null, StatusCodes.Status400BadRequest, "Запит більше не дійсний. Почніть реєстрацію або вхід знову.");

        if (current.User.EmailConfirmed)
            return (null, StatusCodes.Status400BadRequest, "Електронну пошту вже підтверджено. Увійдіть у систему.");

        if (now < current.ResendAt)
            return (null, StatusCodes.Status429TooManyRequests, "Зачекайте перед повторним надсиланням.");

        if (current.ResendCount >= MaxResendCount)
            return (null, StatusCodes.Status429TooManyRequests, "Перевищено ліміт повторних надсилань. Спробуйте пізніше.");

        return await CreateAndSendAsync(current.User, current.ResendCount + 1, ct);
    }

    public async Task<(ApplicationUser? User, int StatusCode, string? Error)> VerifyAsync(
        string challengeId,
        string code,
        CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        var challenge = await _db.EmailVerificationChallenges
            .Include(c => c.User)
            .FirstOrDefaultAsync(c => c.Id == challengeId, ct);

        if (challenge is null || challenge.IsUsed)
            return (null, StatusCodes.Status400BadRequest, "Запит підтвердження недійсний. Запросіть новий код.");

        if (now >= challenge.ExpiresAt)
            return (null, StatusCodes.Status400BadRequest, "Термін дії коду закінчився. Запросіть новий код.");

        if (challenge.Attempts >= MaxVerifyAttempts)
            return (null, StatusCodes.Status429TooManyRequests, "Забагато невдалих спроб. Запросіть новий код.");

        if (!string.Equals(challenge.User.Email, challenge.Email, StringComparison.OrdinalIgnoreCase))
            return (null, StatusCodes.Status400BadRequest, "Запит підтвердження недійсний.");

        if (!VerifyHash(challenge.Id, challenge.Email, code, challenge.CodeHash))
        {
            challenge.Attempts++;
            await _db.SaveChangesAsync(ct);
            return (null, StatusCodes.Status400BadRequest, "Неправильний код підтвердження.");
        }

        challenge.IsUsed = true;
        var others = await _db.EmailVerificationChallenges
            .Where(c => c.UserId == challenge.UserId && !c.IsUsed && c.Id != challenge.Id)
            .ToListAsync(ct);
        foreach (var other in others)
            other.IsUsed = true;

        challenge.User.EmailConfirmed = true;
        await _db.SaveChangesAsync(ct);

        return (challenge.User, StatusCodes.Status200OK, null);
    }

    private static string GenerateCode() =>
        RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");

    private string HashCode(string challengeId, string email, string code)
    {
        var payload = $"{challengeId}:{email.ToLowerInvariant()}:{code}";
        var bytes = HMACSHA256.HashData(_hashKey, Encoding.UTF8.GetBytes(payload));
        return Convert.ToHexString(bytes);
    }

    private bool VerifyHash(string challengeId, string email, string code, string storedHex)
    {
        var computed = Encoding.UTF8.GetBytes(HashCode(challengeId, email, code));
        var expected = Encoding.UTF8.GetBytes(storedHex);
        return CryptographicOperations.FixedTimeEquals(computed, expected);
    }

    private static ChallengeResponse ToDto(EmailVerificationChallenge c) => new()
    {
        VerificationRequired = true,
        ChallengeId = c.Id,
        Email = c.Email,
        ExpiresAt = DateTime.SpecifyKind(c.ExpiresAt, DateTimeKind.Utc),
        ResendAt = DateTime.SpecifyKind(c.ResendAt, DateTimeKind.Utc),
        Message = "Потрібно підтвердити електронну пошту."
    };
}