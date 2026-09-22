using ActionOrange.Api.Adapters.Security;
using ActionOrange.Application.Ports.Outbound;
using ActionOrange.Infrastructure.Adapters.Persistence.Context;
using ActionOrange.Infrastructure.Adapters.Startup;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ActionOrange.Api.Tests;

public class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly string _databaseName = $"test-db-{Guid.NewGuid()}";

    public CustomWebApplicationFactory()
    {
        // O cookie de sessão é Secure: o cliente de teste precisa falar HTTPS para reenviá-lo.
        ClientOptions.BaseAddress = new Uri("https://localhost");
    }

    /// <summary>E-mails "enviados" pela API (convites), para os testes lerem o token do link.</summary>
    public FakeEmailSender Emails { get; } = new();

    /// <summary>Limite de tentativas por minuto nos endpoints de autenticação (alto para não interferir nos testes).</summary>
    protected virtual int TentativasPorMinuto => int.MaxValue;

    protected override void ConfigureWebHost(Microsoft.AspNetCore.Hosting.IWebHostBuilder builder)
    {
        // Os testes montam seus próprios cenários: as organizações de demonstração tornariam as contagens imprevisíveis.
        builder.UseSetting(DadosDeDemonstracaoSeeder.ChaveHabilitado, "false");

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<AppDbContext>();

            var efDescriptors = services
                .Where(d => d.ServiceType.Namespace?.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.Ordinal) == true
                    || d.ServiceType.Namespace?.StartsWith("Npgsql", StringComparison.Ordinal) == true)
                .ToList();
            foreach (var descriptor in efDescriptors)
                services.Remove(descriptor);

            services.AddDbContext<AppDbContext>(options =>
                options.UseInMemoryDatabase(_databaseName));

            services.RemoveAll<IEmailSender>();
            services.AddSingleton<IEmailSender>(Emails);

            services.PostConfigure<AutenticacaoOptions>(options =>
            {
                options.TentativasPorMinuto = TentativasPorMinuto;
                // Sem cache: inativações e suspensões precisam derrubar a sessão já na requisição seguinte.
                options.CacheValidacaoSessaoSegundos = 0;
            });
        });
    }
}
