using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;
using UserService.Core.DTOs;
using UserService.Core.Email;
using UserService.Core.Interfaces;
using UserService.Core.Settings;

namespace UserService.Infrastructure.Services;

public class EmailService(IOptions<EmailSettings> options) : IEmailService
{
    private readonly EmailSettings _settings = options.Value;

    public async Task SendSupportTicketNotificationAsync(SupportTicketResponseDto ticket)
    {
        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(_settings.FromName, _settings.FromEmail));
        message.To.Add(MailboxAddress.Parse(_settings.SupportTicketRecipientEmail));
        message.Subject = SupportTicketEmailTemplate.BuildSubject(ticket.Subject);

        var bodyBuilder = new BodyBuilder
        {
            HtmlBody = SupportTicketEmailTemplate.BuildBody(ticket)
        };
        message.Body = bodyBuilder.ToMessageBody();

        using var client = new SmtpClient();
        await client.ConnectAsync(
            _settings.SmtpHost,
            _settings.SmtpPort,
            _settings.UseSsl ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTlsWhenAvailable);

        if (!string.IsNullOrWhiteSpace(_settings.SmtpUsername))
            await client.AuthenticateAsync(_settings.SmtpUsername, _settings.SmtpPassword);

        await client.SendAsync(message);
        await client.DisconnectAsync(true);
    }

    public async Task SendLoginCodeAsync(string toEmail, string firstName, string code)
    {
        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(_settings.FromName, _settings.FromEmail));
        message.To.Add(MailboxAddress.Parse(toEmail));
        message.Subject = LoginCodeEmailTemplate.BuildSubject();

        var bodyBuilder = new BodyBuilder
        {
            HtmlBody = LoginCodeEmailTemplate.BuildBody(firstName, code)
        };
        message.Body = bodyBuilder.ToMessageBody();

        using var client = new SmtpClient();
        await client.ConnectAsync(
            _settings.SmtpHost,
            _settings.SmtpPort,
            _settings.UseSsl ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTlsWhenAvailable);

        if (!string.IsNullOrWhiteSpace(_settings.SmtpUsername))
            await client.AuthenticateAsync(_settings.SmtpUsername, _settings.SmtpPassword);

        await client.SendAsync(message);
        await client.DisconnectAsync(true);
    }
}
