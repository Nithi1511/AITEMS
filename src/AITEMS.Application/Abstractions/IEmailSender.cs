namespace AITEMS.Application.Abstractions;

public sealed record EmailMessage(string To, string Subject, string HtmlBody);

public interface IEmailSender
{
    /// <summary>Sends a message. Returns false (after logging) when delivery fails; it never throws.</summary>
    Task<bool> SendAsync(EmailMessage message, CancellationToken cancellationToken = default);
}
