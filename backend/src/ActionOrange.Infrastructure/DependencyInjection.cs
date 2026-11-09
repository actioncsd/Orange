using ActionOrange.Application.Ports.Outbound;
using ActionOrange.Infrastructure.Adapters.Emailing;
using ActionOrange.Infrastructure.Adapters.Persistence;
using ActionOrange.Infrastructure.Adapters.Persistence.Context;
using ActionOrange.Infrastructure.Adapters.Persistence.Repositories;
using ActionOrange.Infrastructure.Adapters.Security;
using ActionOrange.Infrastructure.Adapters.System;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ActionOrange.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("DefaultConnection")));

        services.AddScoped<IOrganizacaoRepository, OrganizacaoRepository>();
        services.AddScoped<IContaRepository, ContaRepository>();
        services.AddScoped<IParceiroRepository, ParceiroRepository>();
        services.AddScoped<IProjetoRepository, ProjetoRepository>();
        services.AddScoped<ITipoGerenteRepository, TipoGerenteRepository>();
        services.AddScoped<ITipoDeProjetoRepository, TipoDeProjetoRepository>();
        services.AddScoped<IProjetoGerenteRepository, ProjetoGerenteRepository>();
        services.AddScoped<IArquivoPropostaRepository, ArquivoPropostaRepository>();
        services.AddScoped<IVinculoRepository, VinculoRepository>();
        services.AddScoped<IPlanejamentoProjetoRepository, PlanejamentoProjetoRepository>();
        services.AddScoped<IApontamentoProjetoRepository, ApontamentoProjetoRepository>();
        services.AddScoped<IUsuarioRepository, UsuarioRepository>();
        services.AddScoped<IDashboardRepository, DashboardRepository>();
        services.AddScoped<IConviteRepository, ConviteRepository>();
        services.AddScoped<IMinhaAreaRepository, MinhaAreaRepository>();
        services.AddScoped<IPlataformaRepository, PlataformaRepository>();
        services.AddScoped<IUnitOfWork, EfUnitOfWork>();

        services.AddSingleton<IDateProvider, SystemDateProvider>();
        services.AddSingleton<IPasswordHasher, BCryptPasswordHasher>();
        services.AddSingleton<ISecureTokenGenerator, SecureTokenGenerator>();

        // Quando 'Brevo:ApiKey' está configurada, o envio de e-mail usa a API HTTP do Brevo
        // (contorna bloqueios de porta SMTP em hosts como o Render). Sem essa chave, cai no SMTP
        // tradicional (MailKit) — usado localmente com o Mailpit, sem nenhuma configuração extra.
        if (!string.IsNullOrWhiteSpace(configuration["Brevo:ApiKey"]))
        {
            services.AddHttpClient<IEmailSender, BrevoEmailSender>(client =>
                client.BaseAddress = new Uri("https://api.brevo.com/"));
        }
        else
        {
            services.AddScoped<IEmailSender, SmtpEmailSender>();
        }

        return services;
    }
}
