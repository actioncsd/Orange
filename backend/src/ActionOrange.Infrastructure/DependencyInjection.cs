using ActionOrange.Application.Ports.Outbound;
using ActionOrange.Infrastructure.Adapters.Emailing;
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
        services.AddScoped<IPlanejamentoProjetoRepository, PlanejamentoProjetoRepository>();
        services.AddScoped<IApontamentoProjetoRepository, ApontamentoProjetoRepository>();
        services.AddScoped<IUsuarioRepository, UsuarioRepository>();
        services.AddScoped<IDashboardRepository, DashboardRepository>();
        services.AddScoped<IConviteParceiroRepository, ConviteParceiroRepository>();

        services.AddSingleton<IDateProvider, SystemDateProvider>();
        services.AddSingleton<IPasswordHasher, BCryptPasswordHasher>();
        services.AddSingleton<ISecureTokenGenerator, SecureTokenGenerator>();
        services.AddScoped<ITokenGenerator, JwtTokenGenerator>();
        services.AddScoped<IEmailSender, SmtpEmailSender>();

        return services;
    }
}
