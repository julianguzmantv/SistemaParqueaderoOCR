using MailKit.Net.Smtp;
using Microsoft.Extensions.Options;
using MailKit.Security;
using MimeKit;
using Parqueadero.Config;
using Parqueadero.Services.Interfaces;
using Parqueadero.Models;
using Microsoft.Extensions.Logging;

namespace Parqueadero.Services;

public class EmailServicio : IEmailServicio
{
    private readonly EmailConfig _emailConfig;
    private readonly ApplicationDbContext _db;
    private readonly ILogger<EmailServicio> _logger;

    public EmailServicio(IOptions<EmailConfig> emailConfig, ApplicationDbContext db, ILogger<EmailServicio> logger)
    {
        _emailConfig = emailConfig.Value;
        _db = db;
        _logger = logger;
    }

    public async Task Enviar(string correo, string asunto, string cuerpo, IEnumerable<EmailAttachment>? attachments = null, int? existingEmailLogId = null)
    {
        EmailLog? emailLog = null;

        if (existingEmailLogId != null)
        {
            emailLog = await _db.EmailLogs.FindAsync(existingEmailLogId.Value);
        }

        if (emailLog == null)
        {
            emailLog = new EmailLog
            {
                To = correo,
                Subject = asunto,
                Body = cuerpo,
                Status = "Pending",
                AttemptCount = 0,
                CreatedAt = DateTime.UtcNow
            };

            _db.Add(emailLog);
            await _db.SaveChangesAsync();
        }
        else
        {
            // Update the existing log to reflect the attempted resend
            emailLog.Subject = asunto;
            emailLog.Body = cuerpo;
            emailLog.Status = "Pending";
            // keep CreatedAt as original, do not reset AttemptCount here (it will be incremented on send)
            await _db.SaveChangesAsync();
        }

        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(_emailConfig.DisplayName, _emailConfig.Email));
        message.To.Add(MailboxAddress.Parse(correo));
        message.Subject = asunto;

        var cuerpobuilder = new BodyBuilder
        {
            HtmlBody = cuerpo
        };

        long totalAttachmentBytes = 0;
        if (attachments != null)
        {
            foreach (var att in attachments)
            {
                try
                {
                    cuerpobuilder.Attachments.Add(att.FileName, att.Content);
                    totalAttachmentBytes += att.Content?.LongLength ?? 0;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Fallo al adjuntar archivo {FileName}", att.FileName);
                }
            }
        }

        message.Body = cuerpobuilder.ToMessageBody();

        using var client = new SmtpClient();
        try
        {
            await client.ConnectAsync(_emailConfig.Host, _emailConfig.Port, SecureSocketOptions.StartTls);
            await client.AuthenticateAsync(_emailConfig.Email, _emailConfig.Password);
            await client.SendAsync(message);
            await client.DisconnectAsync(true);

            emailLog.Status = "Sent";
            emailLog.SentAt = DateTime.UtcNow;
            emailLog.AttemptCount += 1;
            if (attachments != null)
            {
                emailLog.AttachmentFileName = attachments.FirstOrDefault()?.FileName;
                emailLog.AttachmentSizeBytes = totalAttachmentBytes;
            }
            await _db.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending email to {To}", correo);
            emailLog.Status = "Failed";
            emailLog.ErrorMessage = ex.Message;
            emailLog.AttemptCount += 1;
            await _db.SaveChangesAsync();
            throw;
        }
    }
}