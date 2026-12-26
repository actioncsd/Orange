using ActionOrange.Application.Ports.Outbound;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Configuration;
using MimeKit;

namespace ActionOrange.Infrastructure.Adapters.Emailing;

public class SmtpEmailSender(IConfiguration configuration) : IEmailSender
{
    public async Task SendAsync(EmailMessage mensagem, CancellationToken cancellationToken = default)
    {
        var host = configuration["Smtp:Host"]
            ?? throw new InvalidOperationException("Configuração 'Smtp:Host' não definida.");
        var port = int.TryParse(configuration["Smtp:Port"], out var porta) ? porta : 587;
        var usuario = configuration["Smtp:User"];
        var senha = configuration["Smtp:Password"];
        var remetenteEmail = configuration["Smtp:From"] ?? usuario ?? "no-reply@actionorange.local";
        var remetenteNome = configuration["Smtp:FromName"] ?? "Action Orange";

        var email = new MimeMessage();
        email.From.Add(new MailboxAddress(remetenteNome, remetenteEmail));
        email.To.Add(MailboxAddress.Parse(mensagem.Destinatario));
        email.Subject = mensagem.Assunto;
        email.Body = new TextPart("html") { Text = mensagem.CorpoHtml };

        using var client = new SmtpClient();
        await client.ConnectAsync(host, port, SecureSocketOptions.Auto, cancellationToken);

        if (!string.IsNullOrWhiteSpace(usuario) && !string.IsNullOrWhiteSpace(senha))
            await client.AuthenticateAsync(usuario, senha, cancellationToken);

        await client.SendAsync(email, cancellationToken);
        await client.DisconnectAsync(true, cancellationToken);
    }
}
