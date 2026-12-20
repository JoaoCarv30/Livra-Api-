namespace Integration.EmailSender;

public interface IEmailSender
{
    bool IsDeferred => false;
    Task SendEmailAsync(string email, string subject, string htmlMessage, CancellationToken cancellationToken = default);
}
