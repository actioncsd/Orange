namespace ActionOrange.Application.Ports.Outbound;

public record EmailMessage(string Destinatario, string Assunto, string CorpoHtml);

public interface IEmailSender
{
    Task SendAsync(EmailMessage mensagem, CancellationToken cancellationToken = default);
}
