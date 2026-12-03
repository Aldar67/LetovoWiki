using System.Collections.Concurrent;
using System.Net;
using System.Net.Mail;
using LetovoWiki.Data;
using Microsoft.AspNetCore.Identity;

namespace LetovoWiki.Services;

/// <summary>
/// Режим разработки: письма не отправляются, ссылка пишется в лог и запоминается,
/// чтобы страница «проверьте почту» могла показать её (только в Development).
/// </summary>
public class DevEmailSender(ILogger<DevEmailSender> logger) : IEmailSender<ApplicationUser>
{
    private readonly ConcurrentDictionary<string, string> _links = new(StringComparer.OrdinalIgnoreCase);

    public bool TryGetLink(string email, out string link) => _links.TryGetValue(email, out link!);

    public Task SendConfirmationLinkAsync(ApplicationUser user, string email, string confirmationLink)
    {
        _links[email] = WebUtility.HtmlDecode(confirmationLink);
        logger.LogWarning("DEV: ссылка подтверждения для {Email}: {Link}", email, _links[email]);
        return Task.CompletedTask;
    }

    public Task SendPasswordResetLinkAsync(ApplicationUser user, string email, string resetLink) =>
        Task.CompletedTask;

    public Task SendPasswordResetCodeAsync(ApplicationUser user, string email, string resetCode) =>
        Task.CompletedTask;
}

/// <summary>Реальная отправка через SMTP. Включается, если задана секция Smtp (Host, Port, User, Password, From).</summary>
public class SmtpEmailSender(IConfiguration config) : IEmailSender<ApplicationUser>
{
    public Task SendConfirmationLinkAsync(ApplicationUser user, string email, string confirmationLink) =>
        SendAsync(email, "Подтверждение email — LetovoWiki",
            $"<p>Здравствуйте, {WebUtility.HtmlEncode(user.DisplayName)}!</p>" +
            $"<p>Подтвердите адрес, перейдя по <a href=\"{confirmationLink}\">ссылке</a>.</p>");

    public Task SendPasswordResetLinkAsync(ApplicationUser user, string email, string resetLink) =>
        Task.CompletedTask; // сброс пароля в первую версию не входит

    public Task SendPasswordResetCodeAsync(ApplicationUser user, string email, string resetCode) =>
        Task.CompletedTask;

    private async Task SendAsync(string to, string subject, string html)
    {
        var s = config.GetSection("Smtp");
        using var client = new SmtpClient(s["Host"], s.GetValue("Port", 587))
        {
            EnableSsl = true,
            Credentials = new NetworkCredential(s["User"], s["Password"])
        };
        using var message = new MailMessage(s["From"] ?? s["User"]!, to, subject, html) { IsBodyHtml = true };
        await client.SendMailAsync(message);
    }
}
