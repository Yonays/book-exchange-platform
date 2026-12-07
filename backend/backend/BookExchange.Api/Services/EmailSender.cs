using System.Net;
using System.Net.Http.Json;
using System.Net.Mail;

namespace BookExchange.Api.Services;

public interface IEmailSender
{
    Task SendVerificationCodeAsync(string toEmail, string displayName, string code, CancellationToken ct = default);
}

public class EmailSender : IEmailSender
{
    private readonly IConfiguration _config;
    private readonly IHostEnvironment _env;
    private readonly IHttpClientFactory _http;
    private readonly ILogger<EmailSender> _logger;

    public EmailSender(
        IConfiguration config,
        IHostEnvironment env,
        IHttpClientFactory http,
        ILogger<EmailSender> logger)
    {
        _config = config;
        _env = env;
        _http = http;
        _logger = logger;
    }

    public async Task SendVerificationCodeAsync(string toEmail, string displayName, string code, CancellationToken ct = default)
    {
        var subject = "Підтвердження пошти — BookExchange";
        var textBody =
            $"Вітаємо, {displayName}!\n\n" +
            $"Ваш код підтвердження для BookExchange: {code}\n" +
            $"Код дійсний протягом 10 хвилин.\n\n" +
            $"Якщо ви не реєструвалися на BookExchange, просто проігноруйте цей лист.";

        var brevoKey = _config["Email:BrevoApiKey"];
        var resendKey = _config["Email:ResendApiKey"];
        var smtpHost = _config["Email:SmtpHost"];
        var fromName = _config["Email:FromName"] ?? "BookExchange";
        var fromAddress = _config["Email:FromAddress"];

        if (!string.IsNullOrWhiteSpace(brevoKey))
        {
            if (string.IsNullOrWhiteSpace(fromAddress))
                throw new InvalidOperationException("Email:FromAddress не задано для Brevo.");

            var client = _http.CreateClient();
            using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.brevo.com/v3/smtp/email");
            request.Headers.Add("api-key", brevoKey);
            request.Content = JsonContent.Create(new
            {
                sender = new { name = fromName, email = fromAddress },
                to = new[] { new { email = toEmail, name = displayName } },
                subject,
                textContent = textBody
            });

            using var response = await client.SendAsync(request, ct);
            if (!response.IsSuccessStatusCode)
            {
                var err = await response.Content.ReadAsStringAsync(ct);
                _logger.LogError("Brevo API error ({Status}): {Body}", response.StatusCode, err);
                throw new InvalidOperationException("Не вдалося надіслати лист підтвердження.");
            }
            return;
        }

        if (!string.IsNullOrWhiteSpace(resendKey))
        {
            if (string.IsNullOrWhiteSpace(fromAddress))
                throw new InvalidOperationException("Email:FromAddress не задано для Resend.");

            var client = _http.CreateClient();
            using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.resend.com/emails");
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", resendKey);
            request.Content = JsonContent.Create(new
            {
                from = $"{fromName} <{fromAddress}>",
                to = new[] { toEmail },
                subject,
                text = textBody
            });

            using var response = await client.SendAsync(request, ct);
            if (!response.IsSuccessStatusCode)
            {
                var err = await response.Content.ReadAsStringAsync(ct);
                _logger.LogError("Resend API error ({Status}): {Body}", response.StatusCode, err);
                throw new InvalidOperationException("Не вдалося надіслати лист підтвердження.");
            }
            return;
        }

        if (!string.IsNullOrWhiteSpace(smtpHost))
        {
            var smtpPort = _config.GetValue("Email:SmtpPort", 587);
            var smtpUser = _config["Email:SmtpUser"] ?? "";
            var smtpPass = _config["Email:SmtpPass"] ?? "";
            var enableSsl = _config.GetValue("Email:EnableSsl", true);
            var senderEmail = !string.IsNullOrWhiteSpace(fromAddress) ? fromAddress : smtpUser;

            if (string.IsNullOrWhiteSpace(senderEmail))
                throw new InvalidOperationException("Email:FromAddress або Email:SmtpUser не задано.");

            using var smtp = new SmtpClient(smtpHost, smtpPort)
            {
                EnableSsl = enableSsl,
                Timeout = 15000,
                Credentials = string.IsNullOrWhiteSpace(smtpUser)
                    ? CredentialCache.DefaultNetworkCredentials
                    : new NetworkCredential(smtpUser, smtpPass)
            };

            using var msg = new MailMessage
            {
                From = new MailAddress(senderEmail, fromName),
                Subject = subject,
                Body = textBody,
                IsBodyHtml = false
            };
            msg.To.Add(toEmail);

            await smtp.SendMailAsync(msg, ct);
            return;
        }

        if (_env.IsDevelopment())
        {
            _logger.LogWarning(
                "=== [DEV EMAIL] Пошта не налаштована. Код підтвердження для {Email}: {Code} ===",
                toEmail, code);
            return;
        }

        throw new InvalidOperationException("Поштовий сервіс не налаштовано.");
    }
}