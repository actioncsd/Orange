using ActionOrange.Application.Abstractions;
using ActionOrange.Domain.Abstractions;
using ActionOrange.Domain.Entities;
using ActionOrange.Domain.Enums;
using ActionOrange.Infrastructure.Adapters.Persistence.Context;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ActionOrange.Api.Tests;

public class FiltroTenantTests
{
    // Usuario ainda carrega OrganizacaoId, mas é consultado no login (anônimo) e vira identidade global na Fase 2.
    private static readonly Type[] EntidadesForaDoFiltro = [typeof(Usuario)];

    private sealed class TenantFixo(Guid organizacaoId) : ITenantContext
    {
        public Guid OrganizacaoId { get; } = organizacaoId;
        public Guid? ParceiroId => null;
        public PerfilUsuario Perfil => PerfilUsuario.Administrador;
        public bool EhAdminGeral => false;
    }

    private static AppDbContext CriarContexto(string banco, Guid organizacaoId) => new(
        new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(banco).Options,
        new TenantFixo(organizacaoId));

    [Fact]
    public void TodaEntidadeComOrganizacaoId_DeveImplementarITenantEntity()
    {
        var entidadesSemMarcacao = typeof(Organizacao).Assembly.GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false } && t.GetProperty(nameof(ITenantEntity.OrganizacaoId)) is not null)
            .Where(t => !typeof(ITenantEntity).IsAssignableFrom(t) && !EntidadesForaDoFiltro.Contains(t))
            .Select(t => t.Name)
            .ToList();

        Assert.Empty(entidadesSemMarcacao);
    }

    [Fact]
    public void TodaEntidadeDeTenant_DeveTerFiltroDeConsulta()
    {
        using var contexto = CriarContexto(Guid.NewGuid().ToString(), Guid.NewGuid());

        var entidadesSemFiltro = contexto.Model.GetEntityTypes()
            .Where(t => typeof(ITenantEntity).IsAssignableFrom(t.ClrType) && t.GetDeclaredQueryFilters().Count == 0)
            .Select(t => t.ClrType.Name)
            .ToList();

        Assert.Empty(entidadesSemFiltro);
    }

    [Fact]
    public async Task Consultas_DevemRetornarApenasDadosDaOrganizacaoDoContextoAtual()
    {
        var banco = Guid.NewGuid().ToString();
        var organizacaoA = Guid.NewGuid();
        var organizacaoB = Guid.NewGuid();
        var hoje = DateOnly.FromDateTime(DateTime.UtcNow);

        await using (var contexto = CriarContexto(banco, organizacaoA))
        {
            contexto.ApontamentosProjeto.Add(ApontamentoProjeto.Create(organizacaoA, Guid.NewGuid(), hoje, Guid.NewGuid(), "A", 4m, hoje));
            contexto.ApontamentosProjeto.Add(ApontamentoProjeto.Create(organizacaoB, Guid.NewGuid(), hoje, Guid.NewGuid(), "B", 2m, hoje));
            await contexto.SaveChangesAsync();
        }

        // Instâncias diferentes do contexto compartilham o mesmo modelo: o filtro precisa usar o tenant de cada uma.
        await using var contextoA = CriarContexto(banco, organizacaoA);
        await using var contextoB = CriarContexto(banco, organizacaoB);
        await using var contextoAnonimo = CriarContexto(banco, Guid.Empty);

        Assert.Equal("A", Assert.Single(await contextoA.ApontamentosProjeto.ToListAsync()).DescricaoAtividade);
        Assert.Equal("B", Assert.Single(await contextoB.ApontamentosProjeto.ToListAsync()).DescricaoAtividade);
        Assert.Empty(await contextoAnonimo.ApontamentosProjeto.ToListAsync());
        Assert.Equal(2, await contextoAnonimo.ApontamentosProjeto.IgnoreQueryFilters().CountAsync());
    }
}
