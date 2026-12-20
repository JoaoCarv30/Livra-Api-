using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Integration.EmailSender;

public class EmailSender : IEmailSender
{
    private readonly ILogger _logger;
    private readonly EmailOptions _emailOptions;
    private readonly Func<MailMessage, CancellationToken, Task>? _deliver;

    public EmailSender(IOptions<EmailOptions> emailOptions, ILogger<EmailSender> logger)
    {
        _emailOptions = emailOptions.Value;
        _logger = logger;
    }

    internal EmailSender(IOptions<EmailOptions> emailOptions, ILogger<EmailSender> logger,
        Func<MailMessage, CancellationToken, Task> deliver) : this(emailOptions, logger)
    {
        _deliver = deliver;
    }

    public async Task SendEmailAsync(string toEmail, string subject, string message, CancellationToken cancellationToken = default)
    {
        await Execute(toEmail, subject, message, cancellationToken);
    }

    private async Task Execute(string toEmail, string subject, string message, CancellationToken cancellationToken)
    {
        try
        {
            if (!MailAddress.TryCreate(_emailOptions.From, out _) || string.IsNullOrWhiteSpace(_emailOptions.Host) ||
                _emailOptions.Port is < 1 or > 65535)
                throw new SmtpException("SMTP is not configured.");
            var from = new MailAddress(_emailOptions.From);
            var to = new MailAddress(toEmail);
            using var mailMessage = new MailMessage(from, to)
            {
                IsBodyHtml = true,
                From = from,
                Subject = subject,
                Body = message,
            };

            if (!string.IsNullOrEmpty(_emailOptions.Bcc))
            {
                var bccs = _emailOptions.Bcc.Split(";");
                foreach (var bcc in bccs)
                {
                    MailAddress blindCopy = new MailAddress(bcc);
                    mailMessage.Bcc.Add(blindCopy);
                }
            }

            using var smtpClient = new SmtpClient(_emailOptions.Host, _emailOptions.Port)
            {
                UseDefaultCredentials = _emailOptions.UseDefaultCredentials,
                Credentials = new NetworkCredential(_emailOptions.CredencialUser, _emailOptions.CredencialPassword),
                EnableSsl = _emailOptions.EnableSsl,
                DeliveryMethod = SmtpDeliveryMethod.Network,
            };

            if (_deliver is null)
            {
                await smtpClient.SendMailAsync(mailMessage, cancellationToken);
            }
            else
            {
                await _deliver(mailMessage, cancellationToken);
            }
        }
        catch (Exception e)
        {
            _logger.LogError("SMTP delivery failed with {ErrorType}", e.GetType().Name);
            throw;
        }
    }

}
