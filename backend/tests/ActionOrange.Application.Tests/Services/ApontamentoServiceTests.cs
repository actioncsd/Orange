using ActionOrange.Application.Commands;
using ActionOrange.Application.Ports.Outbound;
using ActionOrange.Application.Queries;
using ActionOrange.Application.Services;
using ActionOrange.Domain.Entities;
using ActionOrange.Domain.Enums;
using ActionOrange.Domain.Exceptions;
using Moq;
using Xunit;

namespace ActionOrange.Application.Tests.Services;

public class ApontamentoServiceTests
{
    private static readonly Guid OrganizacaoId = Guid.NewGuid();
    private static readonly DateOnly Hoje = new(2026, 8, 4);

    private readonly Mock<IApontamentoProjetoRepository> _apontamentoRepositoryMock = new();
    private readonly Mock<IParceiroRepository> _parceiroRepositoryMock = new();
    private readonly Mock<IProjetoRepository> _projetoRepositoryMock = new();
    private readonly Mock<IPlanejamentoProjetoRepository> _planejamentoRepositoryMock = new();
    private readonly Mock<IDateProvider> _dateProviderMock = new();
    private readonly Mock<IUnitOfWork> _unitOfWorkMock = new();

    private ApontamentoService CriarService(PerfilUsuario perfil = PerfilUsuario.Administrador, Guid? parceiroId = null)
        => new(_apontamentoRepositoryMock.Object, _parceiroRepositoryMock.Object, _projetoRepositoryMock.Object,
            _planejamentoRepositoryMock.Object, _dateProviderMock.Object, _unitOfWorkMock.Object,
            new FakeTenantContext(OrganizacaoId, parceiroId, perfil), TestMapper.Create());

    private static Parceiro CriarParceiro(FuncaoParceiro funcao = FuncaoParceiro.Desenvolvedor)
        => Parceiro.Create(OrganizacaoId, "Fulano", "111.444.777-35", TipoContratoParceiro.CltPj8Horas, funcao, 40m);

    private static Projeto CriarProjeto()
        => Projeto.Create(OrganizacaoId, Guid.NewGuid(), "P001", "Projeto X", "Descrição", Guid.NewGuid(), TipoProjeto.Ams, 1000m, 2000m, 10m);

    private void ConfigurarVinculoAtivo(Projeto projeto, Parceiro parceiro)
        => _planejamentoRepositoryMock
            .Setup(r => r.GetVinculoAtivoAsync(projeto.Id, parceiro.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(PlanejamentoProjeto.Create(OrganizacaoId, projeto.Id, parceiro.Id, 100, parceiro.CustoHora));

    [Fact]
    public async Task CreateAsync_WhenParceiroEhAdministrativo_ShouldThrowDomainException()
    {
        var parceiro = CriarParceiro(FuncaoParceiro.Administrativo);
        _parceiroRepositoryMock.Setup(r => r.GetByIdAsync(parceiro.Id, It.IsAny<CancellationToken>())).ReturnsAsync(parceiro);
        _dateProviderMock.Setup(d => d.Today()).Returns(Hoje);

        await Assert.ThrowsAsync<DomainException>(() =>
            CriarService().CreateAsync(new CriarApontamentoCommand(parceiro.Id, Hoje, Guid.NewGuid(), "Atividade", 8m)));

        _apontamentoRepositoryMock.Verify(r => r.AddAsync(It.IsAny<ApontamentoProjeto>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_SemVinculoAtivo_ShouldThrowDomainException()
    {
        var parceiro = CriarParceiro();
        var projeto = CriarProjeto();

        _parceiroRepositoryMock.Setup(r => r.GetByIdAsync(parceiro.Id, It.IsAny<CancellationToken>())).ReturnsAsync(parceiro);
        _projetoRepositoryMock.Setup(r => r.GetByIdAsync(projeto.Id, It.IsAny<CancellationToken>())).ReturnsAsync(projeto);
        _planejamentoRepositoryMock
            .Setup(r => r.GetVinculoAtivoAsync(projeto.Id, parceiro.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((PlanejamentoProjeto?)null);
        _dateProviderMock.Setup(d => d.Today()).Returns(Hoje);

        var excecao = await Assert.ThrowsAsync<DomainException>(() =>
            CriarService().CreateAsync(new CriarApontamentoCommand(parceiro.Id, Hoje, projeto.Id, "Dev", 4m)));

        Assert.Contains("vínculo ativo", excecao.Message);
        _apontamentoRepositoryMock.Verify(r => r.AddAsync(It.IsAny<ApontamentoProjeto>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_ComVinculoAtivo_ShouldPersistApontamento()
    {
        var parceiro = CriarParceiro();
        var projeto = CriarProjeto();

        _parceiroRepositoryMock.Setup(r => r.GetByIdAsync(parceiro.Id, It.IsAny<CancellationToken>())).ReturnsAsync(parceiro);
        _projetoRepositoryMock.Setup(r => r.GetByIdAsync(projeto.Id, It.IsAny<CancellationToken>())).ReturnsAsync(projeto);
        ConfigurarVinculoAtivo(projeto, parceiro);
        _dateProviderMock.Setup(d => d.Today()).Returns(Hoje);

        var resultado = await CriarService().CreateAsync(new CriarApontamentoCommand(parceiro.Id, Hoje, projeto.Id, "Desenvolvimento", 4m));

        Assert.Equal(4m, resultado.HorasAlocadas);
        _apontamentoRepositoryMock.Verify(r => r.AddAsync(It.IsAny<ApontamentoProjeto>(), It.IsAny<CancellationToken>()), Times.Once);
        _unitOfWorkMock.Verify(u => u.SalvarAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_QuandoGestorTentaProjetoDeOutraOrganizacao_ShouldThrowDomainException()
    {
        var parceiro = CriarParceiro();
        var projetoDeOutraOrganizacao = Projeto.Create(
            Guid.NewGuid(), Guid.NewGuid(), "P999", "Projeto Alheio", "", Guid.NewGuid(), TipoProjeto.Ams, 1m, 2m, 10m);

        _parceiroRepositoryMock.Setup(r => r.GetByIdAsync(parceiro.Id, It.IsAny<CancellationToken>())).ReturnsAsync(parceiro);
        _projetoRepositoryMock
            .Setup(r => r.GetByIdAsync(projetoDeOutraOrganizacao.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(projetoDeOutraOrganizacao);
        _dateProviderMock.Setup(d => d.Today()).Returns(Hoje);

        await Assert.ThrowsAsync<DomainException>(() =>
            CriarService(PerfilUsuario.Gestor).CreateAsync(
                new CriarApontamentoCommand(parceiro.Id, Hoje, projetoDeOutraOrganizacao.Id, "Dev", 4m)));

        _apontamentoRepositoryMock.Verify(r => r.AddAsync(It.IsAny<ApontamentoProjeto>(), It.IsAny<CancellationToken>()), Times.Never);
        _unitOfWorkMock.Verify(u => u.SalvarAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ListAsync_QuandoAdministradorFiltraPorParceiro_ShouldRestringirAOrganizacaoDoTenant()
    {
        var parceiro = CriarParceiro();
        _parceiroRepositoryMock.Setup(r => r.GetByIdAsync(parceiro.Id, It.IsAny<CancellationToken>())).ReturnsAsync(parceiro);
        _apontamentoRepositoryMock.Setup(r => r.GetByFiltrosAsync(It.IsAny<FiltroApontamento>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);

        await CriarService().ListAsync(new ListarApontamentosQuery(parceiro.Id, null, null, null));

        _apontamentoRepositoryMock.Verify(r => r.GetByFiltrosAsync(
            It.Is<FiltroApontamento>(f => f.ParceiroId == parceiro.Id && f.OrganizacaoId == OrganizacaoId),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ListAsync_QuandoColaboradorConsultaOutroParceiro_ShouldReturnVazioSemConsultar()
    {
        var resultado = await CriarService(PerfilUsuario.Colaborador, parceiroId: Guid.NewGuid())
            .ListAsync(new ListarApontamentosQuery(Guid.NewGuid(), null, null, null));

        Assert.Empty(resultado);
        _apontamentoRepositoryMock.Verify(r => r.GetByFiltrosAsync(It.IsAny<FiltroApontamento>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ListAsync_QuandoColaboradorSemParceiro_ShouldReturnVazioSemConsultarOrganizacao()
    {
        var resultado = await CriarService(PerfilUsuario.Colaborador)
            .ListAsync(new ListarApontamentosQuery(null, null, null, null));

        Assert.Empty(resultado);
        _apontamentoRepositoryMock.Verify(r => r.GetByFiltrosAsync(It.IsAny<FiltroApontamento>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task GetResumoHorasDiaAsync_WhenClt8HorasComApenas4HorasApontadas_ShouldReturnIncompleto()
    {
        var parceiro = CriarParceiro();

        _parceiroRepositoryMock.Setup(r => r.GetByIdAsync(parceiro.Id, It.IsAny<CancellationToken>())).ReturnsAsync(parceiro);
        _apontamentoRepositoryMock.Setup(r => r.GetByParceiroEDataAsync(parceiro.Id, Hoje, It.IsAny<CancellationToken>()))
            .ReturnsAsync([ApontamentoProjeto.Create(OrganizacaoId, parceiro.Id, Hoje, Guid.NewGuid(), "Dev", 4m, Hoje)]);

        var resumo = await CriarService().GetResumoHorasDiaAsync(parceiro.Id, Hoje);

        Assert.False(resumo.Completo);
        Assert.Equal("Completar 8 horas diárias", resumo.Mensagem);
    }

    [Fact]
    public async Task GetResumoHorasDiaAsync_WhenEstagiario6HorasComTotalAtingido_ShouldReturnCompleto()
    {
        var parceiro = Parceiro.Create(OrganizacaoId, "Ciclana", "222.555.888-46", TipoContratoParceiro.Estagiario6Horas, FuncaoParceiro.Qa, 30m);

        _parceiroRepositoryMock.Setup(r => r.GetByIdAsync(parceiro.Id, It.IsAny<CancellationToken>())).ReturnsAsync(parceiro);
        _apontamentoRepositoryMock.Setup(r => r.GetByParceiroEDataAsync(parceiro.Id, Hoje, It.IsAny<CancellationToken>()))
            .ReturnsAsync([ApontamentoProjeto.Create(OrganizacaoId, parceiro.Id, Hoje, Guid.NewGuid(), "Testes", 6m, Hoje)]);

        var resumo = await CriarService().GetResumoHorasDiaAsync(parceiro.Id, Hoje);

        Assert.True(resumo.Completo);
        Assert.Null(resumo.Mensagem);
    }

    [Fact]
    public async Task GetResumoHorasDiaAsync_WhenConsultorPontual_ShouldNotRequireMinimumHours()
    {
        var parceiro = Parceiro.Create(OrganizacaoId, "Beltrano", "333.666.999-57", TipoContratoParceiro.ConsultorPontual, FuncaoParceiro.Auditor, 80m);

        _parceiroRepositoryMock.Setup(r => r.GetByIdAsync(parceiro.Id, It.IsAny<CancellationToken>())).ReturnsAsync(parceiro);
        _apontamentoRepositoryMock.Setup(r => r.GetByParceiroEDataAsync(parceiro.Id, Hoje, It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        var resumo = await CriarService().GetResumoHorasDiaAsync(parceiro.Id, Hoje);

        Assert.True(resumo.Completo);
        Assert.Null(resumo.HorasContratadas);
    }
}
