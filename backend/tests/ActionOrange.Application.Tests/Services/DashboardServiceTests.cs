using ActionOrange.Application.Ports.Outbound;
using ActionOrange.Application.Queries;
using ActionOrange.Application.Services;
using ActionOrange.Domain.Enums;
using Moq;
using Xunit;

namespace ActionOrange.Application.Tests.Services;

public class DashboardServiceTests
{
    private static readonly Guid OrganizacaoId = Guid.NewGuid();
    private static readonly ObterDashboardQuery Consulta = new(new DateOnly(2026, 8, 1), new DateOnly(2026, 8, 31));

    private readonly Mock<IDashboardRepository> _repositoryMock = new();

    public DashboardServiceTests()
    {
        _repositoryMock.Setup(r => r.ObterFatosAsync(It.IsAny<FiltroDashboard>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
    }

    [Theory]
    [InlineData(PerfilUsuario.Administrador)]
    [InlineData(PerfilUsuario.Gestor)]
    [InlineData(PerfilUsuario.Colaborador)]
    public async Task ObterAsync_ContagensDeAtivos_ShouldFicarRestritasAOrganizacaoDoUsuario(PerfilUsuario perfil)
    {
        var tenant = new FakeTenantContext(OrganizacaoId, Guid.NewGuid(), perfil);

        await new DashboardService(_repositoryMock.Object, tenant).ObterAsync(Consulta);

        _repositoryMock.Verify(r => r.ContarProjetosAtivosAsync(OrganizacaoId, It.IsAny<CancellationToken>()), Times.Once);
        _repositoryMock.Verify(r => r.ContarParceirosAtivosAsync(OrganizacaoId, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ObterAsync_QuandoAdminDaPlataforma_ShouldFicarRestritoAOrganizacaoDaSessao()
    {
        var tenant = new FakeTenantContext(OrganizacaoId, perfil: null, ehAdminPlataforma: true);

        await new DashboardService(_repositoryMock.Object, tenant).ObterAsync(Consulta);

        _repositoryMock.Verify(r => r.ObterFatosAsync(It.Is<FiltroDashboard>(f => f.OrganizacaoId == OrganizacaoId), It.IsAny<CancellationToken>()), Times.Once);
        _repositoryMock.Verify(r => r.ContarProjetosAtivosAsync(OrganizacaoId, It.IsAny<CancellationToken>()), Times.Once);
        _repositoryMock.Verify(r => r.ContarParceirosAtivosAsync(OrganizacaoId, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData(PerfilUsuario.Gestor)]
    [InlineData(PerfilUsuario.Colaborador)]
    public async Task ObterAsync_QuandoPerfilDeParceiro_ShouldIgnorarParceiroInformadoNaConsulta(PerfilUsuario perfil)
    {
        var proprioParceiroId = Guid.NewGuid();
        var tenant = new FakeTenantContext(OrganizacaoId, proprioParceiroId, perfil);

        await new DashboardService(_repositoryMock.Object, tenant).ObterAsync(Consulta with { ParceiroId = Guid.NewGuid() });

        _repositoryMock.Verify(r => r.ObterFatosAsync(
            It.Is<FiltroDashboard>(f => f.ParceiroId == proprioParceiroId && f.OrganizacaoId == OrganizacaoId),
            It.IsAny<CancellationToken>()), Times.Once);
    }
}
