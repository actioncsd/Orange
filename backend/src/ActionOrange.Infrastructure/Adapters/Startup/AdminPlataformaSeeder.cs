using ActionOrange.Application.Ports.Outbound;
using ActionOrange.Domain.Entities;
using ActionOrange.Domain.ValueObjects;
using ActionOrange.Infrastructure.Adapters.Persistence.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace ActionOrange.Infrastructure.Adapters.Startup;

/// <summary>
/// Cria o primeiro administrador da plataforma a partir da configuração, sem credenciais padrão. Não faz nada quando já
/// existe um administrador da plataforma ou quando a configuração não está completa.
/// </summary>
public static class AdminPlataformaSeeder
{
    public const string ChaveEmail = "Bootstrap:AdminPlataformaEmail";
    public const string ChaveSenha = "Bootstrap:AdminPlataformaSenha";

    // Nomes usados até a Fase 5; continuam aceitos para não quebrar ambientes já configurados.
    private const string ChaveEmailLegada = "Bootstrap:AdminGeralEmail";
    private const string ChaveSenhaLegada = "Bootstrap:AdminGeralSenha";

    private const int TamanhoMinimoSenha = 8;

    public static async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        using var scope = services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var passwordHasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
        var configuration = scope.ServiceProvider.GetRequiredService<IConfiguration>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(AdminPlataformaSeeder));

        var jaExistente = await context.Usuarios
            .Where(u => u.EhAdminPlataforma)
            .Select(u => u.Email)
            .FirstOrDefaultAsync(cancellationToken);

        if (jaExistente is not null)
        {
            // Quem já tem admin da plataforma não recebe outro: sem este log, a configuração parece ter sido ignorada.
            logger.LogInformation(
                "Administrador da plataforma já cadastrado ({Email}); '{ChaveEmail}' e '{ChaveSenha}' não são aplicados.",
                jaExistente.Value, ChaveEmail, ChaveSenha);
            return;
        }

        var email = Ler(configuration, ChaveEmail, ChaveEmailLegada, logger);
        var senha = Ler(configuration, ChaveSenha, ChaveSenhaLegada, logger);

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(senha) || senha.Length < TamanhoMinimoSenha)
        {
            logger.LogWarning(
                "Nenhum administrador da plataforma cadastrado. Defina '{ChaveEmail}' e '{ChaveSenha}' (mínimo {TamanhoMinimo} caracteres) para criá-lo na inicialização.",
                ChaveEmail, ChaveSenha, TamanhoMinimoSenha);
            return;
        }

        Email valorEmail;
        try
        {
            valorEmail = Email.Create(email);
        }
        catch (Domain.Exceptions.DomainException)
        {
            logger.LogError("'{ChaveEmail}' não é um e-mail válido; o administrador da plataforma não foi criado.", ChaveEmail);
            return;
        }

        // Uma conta comum com o mesmo e-mail não é promovida automaticamente: a promoção precisa ser uma decisão explícita.
        if (await context.Usuarios.AnyAsync(u => u.Email == valorEmail, cancellationToken))
        {
            logger.LogError(
                "Já existe uma conta com o e-mail {Email}; o administrador da plataforma não foi criado. Use outro e-mail em '{ChaveEmail}'.",
                valorEmail.Value, ChaveEmail);
            return;
        }

        await context.Usuarios.AddAsync(
            Usuario.CriarAdminPlataforma("Administrador da Plataforma", valorEmail.Value, passwordHasher.Hash(senha)), cancellationToken);
        await context.SaveChangesAsync(cancellationToken);

        logger.LogWarning("Administrador da plataforma criado: {Email}.", valorEmail.Value);
    }

    private static string? Ler(IConfiguration configuration, string chave, string chaveLegada, ILogger logger)
    {
        var valor = configuration[chave];
        if (!string.IsNullOrWhiteSpace(valor))
            return valor;

        valor = configuration[chaveLegada];
        if (!string.IsNullOrWhiteSpace(valor))
            logger.LogWarning("'{ChaveLegada}' está obsoleta; renomeie para '{Chave}'.", chaveLegada, chave);

        return valor;
    }
}
