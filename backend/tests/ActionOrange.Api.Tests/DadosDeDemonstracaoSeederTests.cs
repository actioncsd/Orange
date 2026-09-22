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

public class DadosDeDemonstracaoSeederTests
{
    private sealed class SemTenant : ITenantContext
    {
        public Guid? UsuarioId => null;
        public Guid OrganizacaoId => Guid.Empty;
        public Guid? ParceiroId => null;
        public PerfilUsuario? Perfil => null;
        public bool EhAdminPlataforma => false;
    }

    private static ServiceProvider CriarServicos(Dictionary<string, string?>? configuracao = null)
    {
        var banco = Guid.NewGuid().ToString();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IConfiguration>(new ConfigurationBuilder().AddInMemoryCollection(configuracao ?? []).Build());
        services.AddSingleton<ITenantContext, SemTenant>();
        services.AddSingleton<IPasswordHasher, BCryptPasswordHasher>();
        services.AddDbContext<AppDbContext>(options => options.UseInMemoryDatabase(banco));
        return services.BuildServiceProvider();
    }

    /// <summary>Os dados de tenant ficam fora do filtro global (não há organização ativa fora de uma requisição).</summary>
    private static async Task<T> LerAsync<T>(ServiceProvider servicos, Func<AppDbContext, Task<T>> consulta)
    {
        using var scope = servicos.CreateScope();
        return await consulta(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }

    private static Task<List<Parceiro>> ParceirosAsync(ServiceProvider servicos)
        => LerAsync(servicos, c => c.Parceiros.IgnoreQueryFilters().AsNoTracking().ToListAsync());

    [Fact]
    public async Task SeedAsync_EmBaseVazia_ShouldCriarDuasOrganizacoesCompletas()
    {
        await using var servicos = CriarServicos();

        await DadosDeDemonstracaoSeeder.SeedAsync(servicos);

        Assert.Equal(2, await LerAsync(servicos, c => c.Organizacoes.CountAsync()));
        Assert.Equal(2, await LerAsync(servicos, c => c.Usuarios.CountAsync()));
        Assert.Equal(5, (await ParceirosAsync(servicos)).Count);
        Assert.Equal(2, await LerAsync(servicos, c => c.Contas.IgnoreQueryFilters().CountAsync()));
        Assert.Equal(2, await LerAsync(servicos, c => c.Projetos.IgnoreQueryFilters().CountAsync()));
        Assert.Equal(2, await LerAsync(servicos, c => c.PlanejamentosProjeto.IgnoreQueryFilters().CountAsync()));
        Assert.Equal(5, await LerAsync(servicos, c => c.ApontamentosProjeto.IgnoreQueryFilters().CountAsync()));

        // Nenhum administrador da plataforma: essa conta continua vindo só da configuração.
        Assert.DoesNotContain(await LerAsync(servicos, c => c.Usuarios.ToListAsync()), u => u.EhAdminPlataforma);
    }

    [Fact]
    public async Task SeedAsync_ShouldDarPerfisDiferentesAoBrunoEmCadaOrganizacao()
    {
        await using var servicos = CriarServicos();

        await DadosDeDemonstracaoSeeder.SeedAsync(servicos);

        var usuarios = await LerAsync(servicos, c => c.Usuarios.AsNoTracking().ToListAsync());
        var camila = usuarios.Single(u => u.Email.Value == DadosDeDemonstracaoSeeder.EmailCamila);
        var bruno = usuarios.Single(u => u.Email.Value == DadosDeDemonstracaoSeeder.EmailBruno);
        var parceiros = await ParceirosAsync(servicos);

        Assert.Equal([PerfilUsuario.Administrador, PerfilUsuario.Administrador],
            parceiros.Where(p => p.UsuarioId == camila.Id).Select(p => p.Perfil).ToArray());

        var vinculosDoBruno = parceiros.Where(p => p.UsuarioId == bruno.Id).ToList();
        Assert.Equal(2, vinculosDoBruno.Count);
        Assert.Contains(vinculosDoBruno, p => p.Perfil == PerfilUsuario.Colaborador && p.Funcao == FuncaoParceiro.Desenvolvedor);
        Assert.Contains(vinculosDoBruno, p => p.Perfil == PerfilUsuario.Gestor && p.Funcao == FuncaoParceiro.GerenteDeProjetos);

        // Todo projeto tem um gerente responsável com função de gerência.
        var projetos = await LerAsync(servicos, c => c.Projetos.IgnoreQueryFilters().AsNoTracking().ToListAsync());
        Assert.All(projetos, projeto => Assert.Equal(
            FuncaoParceiro.GerenteDeProjetos,
            parceiros.Single(p => p.Id == projeto.GerenteResponsavelId).Funcao));

        // Senha padrão documentada, para o primeiro acesso.
        Assert.True(servicos.GetRequiredService<IPasswordHasher>().Verify(DadosDeDemonstracaoSeeder.SenhaPadrao, bruno.SenhaHash));
    }

    [Fact]
    public async Task SeedAsync_ExecutadoDuasVezes_ShouldNaoDuplicarNada()
    {
        await using var servicos = CriarServicos();

        await DadosDeDemonstracaoSeeder.SeedAsync(servicos);
        await DadosDeDemonstracaoSeeder.SeedAsync(servicos);

        Assert.Equal(2, await LerAsync(servicos, c => c.Organizacoes.CountAsync()));
        Assert.Equal(2, await LerAsync(servicos, c => c.Usuarios.CountAsync()));
        Assert.Equal(5, (await ParceirosAsync(servicos)).Count);
        Assert.Equal(5, await LerAsync(servicos, c => c.ApontamentosProjeto.IgnoreQueryFilters().CountAsync()));
    }

    [Fact]
    public async Task SeedAsync_ComUsuarioJaCadastrado_ShouldReaproveitarAContaSemAlterarASenha()
    {
        await using var servicos = CriarServicos();

        using (var scope = servicos.CreateScope())
        {
            var contexto = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            contexto.Usuarios.Add(Usuario.Create("Camila Duarte", DadosDeDemonstracaoSeeder.EmailCamila, "hash-antigo"));
            await contexto.SaveChangesAsync();
        }

        await DadosDeDemonstracaoSeeder.SeedAsync(servicos);

        var usuarios = await LerAsync(servicos, c => c.Usuarios.AsNoTracking().ToListAsync());
        var camila = Assert.Single(usuarios, u => u.Email.Value == DadosDeDemonstracaoSeeder.EmailCamila);
        Assert.Equal("hash-antigo", camila.SenhaHash);
        Assert.Equal(2, (await ParceirosAsync(servicos)).Count(p => p.UsuarioId == camila.Id));
    }

    [Fact]
    public async Task SeedAsync_ComCpfDoBrunoEmOutraConta_ShouldCriarSemCpf()
    {
        await using var servicos = CriarServicos();

        using (var scope = servicos.CreateScope())
        {
            var contexto = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            contexto.Usuarios.Add(Usuario.Create("Outra Pessoa", "outra.pessoa@orange.com", "hash", DadosDeDemonstracaoSeeder.CpfBruno));
            await contexto.SaveChangesAsync();
        }

        await DadosDeDemonstracaoSeeder.SeedAsync(servicos);

        var usuarios = await LerAsync(servicos, c => c.Usuarios.AsNoTracking().ToListAsync());
        Assert.Null(Assert.Single(usuarios, u => u.Email.Value == DadosDeDemonstracaoSeeder.EmailBruno).Cpf);
    }

    [Fact]
    public async Task SeedAsync_Desligado_ShouldNaoCriarNada()
    {
        await using var servicos = CriarServicos(new() { [DadosDeDemonstracaoSeeder.ChaveHabilitado] = "false" });

        await DadosDeDemonstracaoSeeder.SeedAsync(servicos);

        Assert.Empty(await LerAsync(servicos, c => c.Organizacoes.ToListAsync()));
        Assert.Empty(await LerAsync(servicos, c => c.Usuarios.ToListAsync()));
    }

    [Fact]
    public async Task SeedAsync_ComSenhaConfigurada_ShouldUsarASenhaDoAmbiente()
    {
        await using var servicos = CriarServicos(new() { [DadosDeDemonstracaoSeeder.ChaveSenha] = "OutraSenha@456" });

        await DadosDeDemonstracaoSeeder.SeedAsync(servicos);

        var camila = await LerAsync(servicos, c => c.Usuarios.AsNoTracking().FirstAsync());
        Assert.True(servicos.GetRequiredService<IPasswordHasher>().Verify("OutraSenha@456", camila.SenhaHash));
    }
}
