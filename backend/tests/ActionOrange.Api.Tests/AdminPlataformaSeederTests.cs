using ActionOrange.Application.Abstractions;
using ActionOrange.Application.Ports.Outbound;
using ActionOrange.Domain.Entities;
using ActionOrange.Domain.Enums;
using ActionOrange.Infrastructure.Adapters.Persistence.Context;
using ActionOrange.Infrastructure.Adapters.Security;
using ActionOrange.Infrastructure.Adapters.Startup;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ActionOrange.Api.Tests;

public class AdminPlataformaSeederTests
{
    private sealed class SemTenant : ITenantContext
    {
        public Guid? UsuarioId => null;
        public Guid OrganizacaoId => Guid.Empty;
        public Guid? ParceiroId => null;
        public PerfilUsuario? Perfil => null;
        public bool EhAdminPlataforma => false;
    }

    private static ServiceProvider CriarServicos(Dictionary<string, string?> configuracao)
    {
        var banco = Guid.NewGuid().ToString();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IConfiguration>(new ConfigurationBuilder().AddInMemoryCollection(configuracao).Build());
        services.AddSingleton<ITenantContext, SemTenant>();
        services.AddSingleton<IPasswordHasher, BCryptPasswordHasher>();
        services.AddDbContext<AppDbContext>(options => options.UseInMemoryDatabase(banco));
        return services.BuildServiceProvider();
    }

    private static async Task<List<Usuario>> UsuariosAsync(ServiceProvider servicos)
    {
        using var scope = servicos.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<AppDbContext>().Usuarios.AsNoTracking().ToListAsync();
    }

    [Fact]
    public async Task SeedAsync_ComConfiguracaoCompleta_ShouldCriarUmaUnicaVez()
    {
        await using var servicos = CriarServicos(new()
        {
            [AdminPlataformaSeeder.ChaveEmail] = "plataforma@orange.local",
            [AdminPlataformaSeeder.ChaveSenha] = "SenhaForte123",
        });

        await AdminPlataformaSeeder.SeedAsync(servicos);
        await AdminPlataformaSeeder.SeedAsync(servicos);

        var admin = Assert.Single(await UsuariosAsync(servicos));
        Assert.True(admin.EhAdminPlataforma);
        Assert.True(servicos.GetRequiredService<IPasswordHasher>().Verify("SenhaForte123", admin.SenhaHash));
    }

    [Fact]
    public async Task SeedAsync_ComChavesAntigasDeAdminGeral_ShouldContinuarFuncionando()
    {
        await using var servicos = CriarServicos(new()
        {
            ["Bootstrap:AdminGeralEmail"] = "legado@orange.local",
            ["Bootstrap:AdminGeralSenha"] = "SenhaForte123",
        });

        await AdminPlataformaSeeder.SeedAsync(servicos);

        Assert.True(Assert.Single(await UsuariosAsync(servicos)).EhAdminPlataforma);
    }

    [Theory]
    [InlineData("plataforma@orange.local", "")]
    [InlineData("plataforma@orange.local", "curta")]
    [InlineData("", "SenhaForte123")]
    [InlineData("email-invalido", "SenhaForte123")]
    public async Task SeedAsync_SemConfiguracaoValida_ShouldNaoCriarNinguem(string email, string senha)
    {
        await using var servicos = CriarServicos(new()
        {
            [AdminPlataformaSeeder.ChaveEmail] = email,
            [AdminPlataformaSeeder.ChaveSenha] = senha,
        });

        await AdminPlataformaSeeder.SeedAsync(servicos);

        Assert.Empty(await UsuariosAsync(servicos));
    }

    [Fact]
    public async Task SeedAsync_ComEmailDeUmaContaComum_ShouldNaoPromoverAConta()
    {
        await using var servicos = CriarServicos(new()
        {
            [AdminPlataformaSeeder.ChaveEmail] = "pessoa@empresa.com.br",
            [AdminPlataformaSeeder.ChaveSenha] = "SenhaForte123",
        });

        using (var scope = servicos.CreateScope())
        {
            var contexto = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            contexto.Usuarios.Add(Usuario.Create("Pessoa Comum", "pessoa@empresa.com.br", "hash"));
            await contexto.SaveChangesAsync();
        }

        await AdminPlataformaSeeder.SeedAsync(servicos);

        Assert.False(Assert.Single(await UsuariosAsync(servicos)).EhAdminPlataforma);
    }
}
