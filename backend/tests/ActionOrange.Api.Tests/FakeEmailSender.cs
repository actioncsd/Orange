using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using ActionOrange.Application.Ports.Outbound;

namespace ActionOrange.Api.Tests;

public partial class FakeEmailSender : IEmailSender
{
    private readonly ConcurrentQueue<EmailMessage> _enviados = new();

    public IReadOnlyCollection<EmailMessage> Enviados => _enviados.ToArray();

    public Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        _enviados.Enqueue(message);
        return Task.CompletedTask;
    }

    /// <summary>Token do link do último convite enviado para o e-mail.</summary>
    public string UltimoTokenPara(string email)
    {
        var mensagem = _enviados.Last(m => m.Destinatario == email);
        return TokenRegex().Match(mensagem.CorpoHtml).Groups[1].Value;
    }

    [GeneratedRegex("token=([0-9a-f]{64})")]
    private static partial Regex TokenRegex();
}
