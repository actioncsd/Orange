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
        services.AddScoped<IEquipeService, EquipeService>();
        services.AddScoped<IProjetoService, ProjetoService>();
        services.AddScoped<ITipoGerenteService, TipoGerenteService>();
        services.AddScoped<ITipoDeProjetoService, TipoDeProjetoService>();
        services.AddScoped<IVinculoService, VinculoService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IDashboardService, DashboardService>();
        services.AddScoped<IRelatorioService, RelatorioService>();
        services.AddScoped<IConviteService, ConviteService>();
        services.AddScoped<IMinhaAreaService, MinhaAreaService>();
        services.AddScoped<IPlataformaService, PlataformaService>();

        return services;
    }
}
