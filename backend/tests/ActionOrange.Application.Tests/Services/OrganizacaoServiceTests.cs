using ActionOrange.Application.Commands;
using ActionOrange.Application.Ports.Outbound;
using ActionOrange.Application.Services;
using ActionOrange.Domain.Entities;
using ActionOrange.Domain.Enums;
using ActionOrange.Domain.ValueObjects;
using Moq;
using Xunit;

namespace ActionOrange.Application.Tests.Services;

public class OrganizacaoServiceTests
{
    private static readonly Guid OrganizacaoId = Guid.NewGuid();

    private readonly Mock<IOrganizacaoRepository> _organizacaoRepositoryMock = new();
    private readonly Mock<IUsuarioRepository> _usuarioRepositoryMock = new();
    private readonly Mock<IParceiroRepository> _parceiroRepositoryMock = new();
    private readonly Mock<IProjetoRepository> _projetoRepositoryMock = new();
    private readonly Mock<ITipoDeProjetoRepository> _tipoDeProjetoRepositoryMock = new();
    private readonly Mock<IUnitOfWork> _unitOfWorkMock = new();

    private OrganizacaoService CriarService()
        => new(
            _organizacaoRepositoryMock.Object, _usuarioRepositoryMock.Object, _parceiroRepositoryMock.Object,
            _projetoRepositoryMock.Object, _tipoDeProjetoRepositoryMock.Object, _unitOfWorkMock.Object,
            new FakeTenantContext(OrganizacaoId, perfil: PerfilUsuario.Administrador), TestMapper.Create());

    private Organizacao ConfigurarOrganizacao(decimal percentualImposto)
    {
        var organizacao = Organizacao.Create(
            "11222333000181",
            EnderecoContato.Create("Org", "Org Ltda", "Rua", "Centro", "SP", "01000000", "SP", "o@o.com", "11987654321"),
            percentualImposto);

        _organizacaoRepositoryMock.Setup(r => r.GetByIdAsync(OrganizacaoId, It.IsAny<CancellationToken>())).ReturnsAsync(organizacao);

        return organizacao;
    }

    private static TipoDeProjeto NovoTipo(bool controlaCustoEVenda)
        => TipoDeProjeto.Create(OrganizacaoId, controlaCustoEVenda ? "Projeto Fechado" : "Sustentação", controlaCustoEVenda ? "PF" : "AMS", controlaCustoEVenda, [(Guid.NewGuid(), true)]);

    private static Projeto NovoProjeto(TipoDeProjeto tipo)
        => Projeto.Create(OrganizacaoId, Guid.NewGuid(), "P001", "Projeto", "", Guid.NewGuid(), tipo.Id, null,
            tipo.ControlaCustoEVenda, tipo.ControlaCustoEVenda ? 1000m : null, tipo.ControlaCustoEVenda ? 2000m : null, 10m);

    private (Projeto Controla, Projeto NaoControla) ConfigurarProjetos()
    {
        var tipoQueControla = NovoTipo(true);
        var tipoSemControle = NovoTipo(false);
        var controla = NovoProjeto(tipoQueControla);
        var naoControla = NovoProjeto(tipoSemControle);

        _tipoDeProjetoRepositoryMock.Setup(r => r.ListarAsync(null, It.IsAny<CancellationToken>()))
            .ReturnsAsync([tipoQueControla, tipoSemControle]);
        _projetoRepositoryMock.Setup(r => r.ListarDaOrganizacaoAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([controla, naoControla]);

        return (controla, naoControla);
    }

    private static AtualizarOrganizacaoCommand Atualizacao(decimal percentualImposto)
        => new("Org", "Org Ltda", "Rua", "Centro", "SP", "01000000", "SP", "o@o.com", "11987654321", percentualImposto);

    [Fact]
    public async Task UpdateAsync_MudandoOPercentualDeImposto_ShouldRecalcularSomenteProjetosQueControlamCustoEVenda()
    {
        ConfigurarOrganizacao(percentualImposto: 10m);
        var (controla, naoControla) = ConfigurarProjetos();

        var impostosAnteriores = controla.Impostos;

        var dto = await CriarService().UpdateAsync(OrganizacaoId, Atualizacao(25m));

        Assert.Equal(25m, dto.PercentualImposto);
        Assert.Equal(500m, controla.Impostos);
        Assert.Equal(500m, controla.MargemPlanejada);
        Assert.NotEqual(impostosAnteriores, controla.Impostos);
        Assert.Null(naoControla.Impostos);
        Assert.Null(naoControla.MargemPlanejada);
        _projetoRepositoryMock.Verify(r => r.UpdateAsync(controla, It.IsAny<CancellationToken>()), Times.Once);
        _projetoRepositoryMock.Verify(r => r.UpdateAsync(naoControla, It.IsAny<CancellationToken>()), Times.Never);
        _unitOfWorkMock.Verify(u => u.SalvarAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UpdateAsync_SemMudancaNoPercentualDeImposto_ShouldNaoConsultarProjetos()
    {
        ConfigurarOrganizacao(percentualImposto: 10m);

        await CriarService().UpdateAsync(OrganizacaoId, Atualizacao(10m));

        _projetoRepositoryMock.Verify(r => r.ListarDaOrganizacaoAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        _tipoDeProjetoRepositoryMock.Verify(r => r.ListarAsync(It.IsAny<bool?>(), It.IsAny<CancellationToken>()), Times.Never);
        _projetoRepositoryMock.Verify(r => r.UpdateAsync(It.IsAny<Projeto>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
