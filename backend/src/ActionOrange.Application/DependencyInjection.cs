using ActionOrange.Application.Abstractions;
using ActionOrange.Application.Mapping;
using ActionOrange.Application.Ports.Inbound;
using ActionOrange.Application.Services;
using FluentValidation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ActionOrange.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddAutoMapper(cfg => cfg.AddProfile<MappingProfile>());
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);

        services.Configure<ConviteOptions>(configuration.GetSection(ConviteOptions.SectionName));

        services.AddScoped<IOrganizacaoService, OrganizacaoService>();
        services.AddScoped<IContaService, ContaService>();
        services.AddScoped<IParceiroService, ParceiroService>();
        services.AddScoped<IProjetoService, ProjetoService>();
        services.AddScoped<IApontamentoService, ApontamentoService>();
        services.AddScoped<IUsuarioService, UsuarioService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IDashboardService, DashboardService>();
        services.AddScoped<IRelatorioService, RelatorioService>();
        services.AddScoped<IConviteService, ConviteService>();
        services.AddScoped<IMinhaAreaService, MinhaAreaService>();

        return services;
    }
}
