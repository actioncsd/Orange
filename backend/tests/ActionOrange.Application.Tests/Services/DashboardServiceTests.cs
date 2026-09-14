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
    public async Task ObterAsync_QuandoAdminGeral_ShouldContarTodasAsOrganizacoes()
    {
        var tenant = new FakeTenantContext(OrganizacaoId, perfil: PerfilUsuario.AdminGeral);

        await new DashboardService(_repositoryMock.Object, tenant).ObterAsync(Consulta);

        _repositoryMock.Verify(r => r.ContarProjetosAtivosAsync(null, It.IsAny<CancellationToken>()), Times.Once);
        _repositoryMock.Verify(r => r.ContarParceirosAtivosAsync(null, It.IsAny<CancellationToken>()), Times.Once);
    }
}
