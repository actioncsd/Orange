using ActionOrange.Application.Ports.Outbound;
using ActionOrange.Application.Queries;
using ActionOrange.Application.Services;
using ActionOrange.Domain.Entities;
using ActionOrange.Domain.Enums;
using Moq;
using Xunit;

namespace ActionOrange.Application.Tests.Services;

public class RelatorioServiceTests
{
    private static readonly Guid OrganizacaoId = Guid.NewGuid();

    private readonly Mock<IDashboardRepository> _dashboardRepositoryMock = new();
    private readonly Mock<IProjetoRepository> _projetoRepositoryMock = new();
    private readonly Mock<ITipoDeProjetoRepository> _tipoDeProjetoRepositoryMock = new();
    private readonly Mock<IParceiroRepository> _parceiroRepositoryMock = new();

    public RelatorioServiceTests()
    {
        _dashboardRepositoryMock.Setup(r => r.ObterFatosAsync(It.IsAny<FiltroDashboard>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
    }

    private RelatorioService CriarService()
        => new(
            _dashboardRepositoryMock.Object, _projetoRepositoryMock.Object, _tipoDeProjetoRepositoryMock.Object,
            _parceiroRepositoryMock.Object, new FakeTenantContext(OrganizacaoId, perfil: PerfilUsuario.Administrador));

    private (Projeto Projeto, TipoDeProjeto Tipo) ConfigurarProjeto(bool controlaCustoEVenda)
    {
        var tipo = TipoDeProjeto.Create(OrganizacaoId, controlaCustoEVenda ? "Projeto Fechado" : "Sustentação", controlaCustoEVenda ? "PF" : "AMS", controlaCustoEVenda, [(Guid.NewGuid(), true)]);
        var projeto = Projeto.Create(OrganizacaoId, Guid.NewGuid(), "P001", "Projeto", "", Guid.NewGuid(), tipo.Id, null, controlaCustoEVenda, controlaCustoEVenda ? 1000m : null, controlaCustoEVenda ? 2000m : null, 10m);

        _projetoRepositoryMock.Setup(r => r.GetByIdAsync(projeto.Id, It.IsAny<CancellationToken>())).ReturnsAsync(projeto);
        _tipoDeProjetoRepositoryMock.Setup(r => r.GetByIdAsync(tipo.Id, It.IsAny<CancellationToken>())).ReturnsAsync(tipo);

        return (projeto, tipo);
    }

    [Fact]
    public async Task ObterRelatorioProjetoAsync_TipoQueControlaCustoEVenda_ShouldExibirValores()
    {
        var (projeto, _) = ConfigurarProjeto(controlaCustoEVenda: true);

        var dto = await CriarService().ObterRelatorioProjetoAsync(new ObterRelatorioProjetoQuery(projeto.Id, new(2026, 1, 1), new(2026, 1, 31)));

        Assert.True(dto.ControlaCustoEVenda);
        Assert.Equal(1000m, dto.CustoComercialPlanejado);
        Assert.Equal(2000m, dto.ValorVenda);
        Assert.Equal(200m, dto.Impostos);
        Assert.Equal(800m, dto.MargemPlanejada);
    }

    [Fact]
    public async Task ObterRelatorioProjetoAsync_TipoSemControleDeCustoEVenda_ShouldOcultarValores()
    {
        var (projeto, _) = ConfigurarProjeto(controlaCustoEVenda: false);

        var dto = await CriarService().ObterRelatorioProjetoAsync(new ObterRelatorioProjetoQuery(projeto.Id, new(2026, 1, 1), new(2026, 1, 31)));

        Assert.False(dto.ControlaCustoEVenda);
        Assert.Null(dto.CustoComercialPlanejado);
        Assert.Null(dto.ValorVenda);
        Assert.Null(dto.Impostos);
        Assert.Null(dto.MargemPlanejada);
    }
}
