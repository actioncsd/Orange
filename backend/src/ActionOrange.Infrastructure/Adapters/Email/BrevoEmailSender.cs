using System.Text;
using System.Text.Json;
using ActionOrange.Application.Ports.Outbound;
using Microsoft.Extensions.Configuration;

namespace ActionOrange.Infrastructure.Adapters.Emailing;

public class BrevoEmailSender(HttpClient httpClient, IConfiguration configuration) : IEmailSender
{
    public async Task SendAsync(EmailMessage mensagem, CancellationToken cancellationToken = default)
    {
        var apiKey = configuration["Brevo:ApiKey"]
            ?? throw new InvalidOperationException("Configuração 'Brevo:ApiKey' não definida.");
        var remetenteEmail = configuration["Brevo:SenderEmail"]
            ?? throw new InvalidOperationException("Configuração 'Brevo:SenderEmail' não definida.");
        var remetenteNome = configuration["Brevo:SenderName"] ?? "Action Orange";

        var payload = new
        {
            sender = new { name = remetenteNome, email = remetenteEmail },
            to = new[] { new { email = mensagem.Destinatario } },
            subject = mensagem.Assunto,
            htmlContent = mensagem.CorpoHtml,
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, "v3/smtp/email")
        {
            Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json"),
        };
        request.Headers.Add("api-key", apiKey);
        request.Headers.Add("Accept", "application/json");

        using var response = await httpClient.SendAsync(request, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var corpo = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new InvalidOperationException($"Falha ao enviar e-mail via Brevo ({(int)response.StatusCode}): {corpo}");
        }
    }
}
