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

public class ConfiguracaoServiceTests
{
    private static readonly Guid OrganizacaoId = Guid.NewGuid();

    private readonly Mock<ITipoDeProjetoRepository> _tipoDeProjetoRepositoryMock = new();
    private readonly Mock<ITipoGerenteRepository> _tipoGerenteRepositoryMock = new();
    private readonly Mock<IProjetoRepository> _projetoRepositoryMock = new();
    private readonly Mock<IOrganizacaoRepository> _organizacaoRepositoryMock = new();
    private readonly Mock<IUnitOfWork> _unitOfWorkMock = new();

    private TipoDeProjetoService CriarServiceDeTipoDeProjeto() => new(
        _tipoDeProjetoRepositoryMock.Object, _tipoGerenteRepositoryMock.Object, _projetoRepositoryMock.Object,
        _organizacaoRepositoryMock.Object, _unitOfWorkMock.Object, new FakeTenantContext(OrganizacaoId, null, PerfilUsuario.Administrador));

    private TipoGerenteService CriarServiceDeTipoGerente() => new(
        _tipoGerenteRepositoryMock.Object, _unitOfWorkMock.Object, new FakeTenantContext(OrganizacaoId, null, PerfilUsuario.Administrador));

    private TipoGerente ConfigurarTipoGerente(bool ativo = true)
    {
        var tipo = TipoGerente.Create(OrganizacaoId, "Gerente de Projeto");
        if (!ativo) tipo.Inativar();
        _tipoGerenteRepositoryMock.Setup(r => r.GetByIdAsync(tipo.Id, It.IsAny<CancellationToken>())).ReturnsAsync(tipo);
        _tipoGerenteRepositoryMock.Setup(r => r.ListarAsync(null, It.IsAny<CancellationToken>())).ReturnsAsync([tipo]);
        return tipo;
    }

    private TipoDeProjeto ConfigurarTipoDeProjeto(TipoGerente tipoGerente)
    {
        var tipo = TipoDeProjeto.Create(OrganizacaoId, "Projeto Fechado", "PF", true, [(tipoGerente.Id, true)]);
        _tipoDeProjetoRepositoryMock.Setup(r => r.GetByIdAsync(tipo.Id, It.IsAny<CancellationToken>())).ReturnsAsync(tipo);
        return tipo;
    }

    [Fact]
    public async Task ProximoCodigoAsync_ShouldPularCodigosJaUtilizados()
    {
        var tipoGerente = ConfigurarTipoGerente();
        var tipo = ConfigurarTipoDeProjeto(tipoGerente);
        tipo.RegistrarCodigoUsado("PF00002");
        _projetoRepositoryMock.Setup(r => r.ExisteComCodigoAsync("PF00003", null, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var proximo = await CriarServiceDeTipoDeProjeto().ProximoCodigoAsync(tipo.Id);

        Assert.Equal("PF00004", proximo.Codigo);
    }

    [Fact]
    public async Task ProximoCodigoAsync_DeTipoDeOutraOrganizacao_ShouldThrowDomainException()
    {
        var tipo = TipoDeProjeto.Create(Guid.NewGuid(), "Projeto Fechado", "PF", true, [(Guid.NewGuid(), true)]);
        _tipoDeProjetoRepositoryMock.Setup(r => r.GetByIdAsync(tipo.Id, It.IsAny<CancellationToken>())).ReturnsAsync(tipo);

        await Assert.ThrowsAsync<DomainException>(() => CriarServiceDeTipoDeProjeto().ProximoCodigoAsync(tipo.Id));
    }

    [Fact]
    public async Task CreateAsync_ComSiglaJaUsada_ShouldThrowCampoInvalido()
    {
        var tipoGerente = ConfigurarTipoGerente();
        _tipoDeProjetoRepositoryMock.Setup(r => r.ExisteComSiglaAsync("PF", null, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var excecao = await Assert.ThrowsAsync<CampoInvalidoException>(() => CriarServiceDeTipoDeProjeto().CreateAsync(
            new CriarTipoDeProjetoCommand("Projeto Fechado", "pf", true, [new GerenteDoTipoInput(tipoGerente.Id, true)])));

        Assert.Equal("Sigla", excecao.Campo);
        _tipoDeProjetoRepositoryMock.Verify(r => r.AddAsync(It.IsAny<TipoDeProjeto>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_ComTipoDeGerenteInativo_ShouldThrowCampoInvalido()
    {
        var inativo = ConfigurarTipoGerente(ativo: false);

        var excecao = await Assert.ThrowsAsync<CampoInvalidoException>(() => CriarServiceDeTipoDeProjeto().CreateAsync(
            new CriarTipoDeProjetoCommand("Projeto Fechado", "PF", true, [new GerenteDoTipoInput(inativo.Id, true)])));

        Assert.Equal("Gerentes", excecao.Campo);
    }

    [Fact]
    public async Task UpdateAsync_ComProjetosEMudancaDeSigla_ShouldThrowCampoInvalido()
    {
        var tipoGerente = ConfigurarTipoGerente();
        var tipo = ConfigurarTipoDeProjeto(tipoGerente);
        _tipoDeProjetoRepositoryMock.Setup(r => r.PossuiProjetosAsync(tipo.Id, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var excecao = await Assert.ThrowsAsync<CampoInvalidoException>(() => CriarServiceDeTipoDeProjeto().UpdateAsync(
            tipo.Id, new AtualizarTipoDeProjetoCommand("Projeto Fechado", "ZZ", true, [new GerenteDoTipoInput(tipoGerente.Id, true)])));

        Assert.Equal("Sigla", excecao.Campo);
    }

    [Fact]
    public async Task UpdateAsync_MantendoTipoDeGerenteQueFicouInativo_ShouldPermitir()
    {
        var tipoGerente = ConfigurarTipoGerente();
        var tipo = ConfigurarTipoDeProjeto(tipoGerente);
        tipoGerente.Inativar();

        var dto = await CriarServiceDeTipoDeProjeto().UpdateAsync(
            tipo.Id, new AtualizarTipoDeProjetoCommand("Novo Nome", "PF", false, [new GerenteDoTipoInput(tipoGerente.Id, false)]));

        Assert.Equal("Novo Nome", dto.Nome);
        Assert.False(dto.ControlaCustoEVenda);
    }

    [Fact]
    public async Task ExcluirAsync_DeTipoComProjetos_ShouldThrowDomainExceptionSemRemover()
    {
        var tipoGerente = ConfigurarTipoGerente();
        var tipo = ConfigurarTipoDeProjeto(tipoGerente);
        _tipoDeProjetoRepositoryMock.Setup(r => r.PossuiProjetosAsync(tipo.Id, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        await Assert.ThrowsAsync<DomainException>(() => CriarServiceDeTipoDeProjeto().ExcluirAsync(tipo.Id));

        _tipoDeProjetoRepositoryMock.Verify(r => r.RemoveAsync(It.IsAny<TipoDeProjeto>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task TipoGerente_CreateAsync_ComNomeJaUsado_ShouldThrowCampoInvalido()
    {
        _tipoGerenteRepositoryMock.Setup(r => r.ExisteComNomeAsync("Gerente de Projeto", null, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var excecao = await Assert.ThrowsAsync<CampoInvalidoException>(() =>
            CriarServiceDeTipoGerente().CreateAsync(new CriarTipoGerenteCommand("Gerente de Projeto")));

        Assert.Equal("Nome", excecao.Campo);
    }

    [Fact]
    public async Task TipoGerente_ExcluirAsync_EmUso_ShouldThrowDomainException()
    {
        var tipo = ConfigurarTipoGerente();
        _tipoGerenteRepositoryMock.Setup(r => r.EmUsoAsync(tipo.Id, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        await Assert.ThrowsAsync<DomainException>(() => CriarServiceDeTipoGerente().ExcluirAsync(tipo.Id));

        _tipoGerenteRepositoryMock.Verify(r => r.RemoveAsync(It.IsAny<TipoGerente>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task TipoGerente_InativarAsync_ShouldDesativarESalvar()
    {
        var tipo = ConfigurarTipoGerente();

        var dto = await CriarServiceDeTipoGerente().InativarAsync(tipo.Id);

        Assert.False(dto.Ativo);
        _unitOfWorkMock.Verify(u => u.SalvarAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}

public class VinculoServiceTests
{
    private static readonly Guid OrganizacaoId = Guid.NewGuid();

    private readonly Mock<IVinculoRepository> _vinculoRepositoryMock = new();
    private readonly Mock<IProjetoRepository> _projetoRepositoryMock = new();
    private readonly Mock<IProjetoGerenteRepository> _projetoGerenteRepositoryMock = new();
    private readonly Mock<ITipoDeProjetoRepository> _tipoDeProjetoRepositoryMock = new();
    private readonly Mock<IParceiroRepository> _parceiroRepositoryMock = new();
    private readonly Mock<IPlanejamentoProjetoRepository> _planejamentoRepositoryMock = new();
    private readonly Mock<IUnitOfWork> _unitOfWorkMock = new();

    private VinculoService CriarService(PerfilUsuario perfil = PerfilUsuario.Administrador, Guid? parceiroId = null) => new(
        _vinculoRepositoryMock.Object, _projetoRepositoryMock.Object, _projetoGerenteRepositoryMock.Object,
        _tipoDeProjetoRepositoryMock.Object, _parceiroRepositoryMock.Object, _planejamentoRepositoryMock.Object,
        _unitOfWorkMock.Object, new FakeTenantContext(OrganizacaoId, parceiroId, perfil));

    private Projeto ConfigurarProjeto(bool ativo = true)
    {
        var projeto = Projeto.Create(
            OrganizacaoId, Guid.NewGuid(), "PRJ", "Projeto", "Descrição", Guid.NewGuid(), Guid.NewGuid(), null, true, 1000m, 2000m, 10m);
        if (!ativo) projeto.Inativar();
        _projetoRepositoryMock.Setup(r => r.GetByIdAsync(projeto.Id, It.IsAny<CancellationToken>())).ReturnsAsync(projeto);
        return projeto;
    }

    private Parceiro ConfigurarMembro(FuncaoParceiro funcao = FuncaoParceiro.Desenvolvedor, bool comAcesso = true, bool ativo = true)
    {
        var membro = Parceiro.Create(
            OrganizacaoId, "Membro", null, TipoContratoParceiro.CltPj8Horas, funcao, 80m, PerfilUsuario.Colaborador,
            comAcesso ? Guid.NewGuid() : null);
        if (!ativo) membro.Inativar();
        _parceiroRepositoryMock.Setup(r => r.GetByIdAsync(membro.Id, It.IsAny<CancellationToken>())).ReturnsAsync(membro);
        return membro;
    }

    [Fact]
    public async Task ObterMatrizAsync_ComoColaborador_ShouldThrowAcessoNegado()
    {
        await Assert.ThrowsAsync<AcessoNegadoException>(() =>
            CriarService(PerfilUsuario.Colaborador, Guid.NewGuid()).ObterMatrizAsync(new BuscarVinculosQuery(null, null, null, null, null)));
    }

    [Fact]
    public async Task ObterMatrizAsync_ComoGestor_ShouldRestringirAosProjetosQueGerencia()
    {
        var gestorId = Guid.NewGuid();
        var projetoId = Guid.NewGuid();
        _projetoGerenteRepositoryMock.Setup(r => r.ListarProjetosDoGerenteAsync(gestorId, It.IsAny<CancellationToken>())).ReturnsAsync([projetoId]);
        _projetoRepositoryMock.Setup(r => r.SearchAsync(It.IsAny<FiltroProjeto>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
        _vinculoRepositoryMock.Setup(r => r.ObterMatrizAsync(It.IsAny<FiltroDaMatriz>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DadosDaMatriz([], [], []));

        await CriarService(PerfilUsuario.Gestor, gestorId).ObterMatrizAsync(new BuscarVinculosQuery(null, null, null, null, null));

        _vinculoRepositoryMock.Verify(r => r.ObterMatrizAsync(
            It.Is<FiltroDaMatriz>(f => f.ProjetosPermitidos != null && f.ProjetosPermitidos.Contains(projetoId)), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task SalvarAsync_ComMembroAdministrativo_ShouldThrowDomainException()
    {
        var projeto = ConfigurarProjeto();
        var membro = ConfigurarMembro(FuncaoParceiro.Administrativo);

        await Assert.ThrowsAsync<DomainException>(() =>
            CriarService().SalvarAsync(new SalvarVinculoCommand(projeto.Id, membro.Id, 40, null)));

        _planejamentoRepositoryMock.Verify(r => r.AddAsync(It.IsAny<PlanejamentoProjeto>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public async Task SalvarAsync_ComMembroSemAcessoOuInativo_ShouldThrowDomainException(bool comAcesso, bool ativo)
    {
        var projeto = ConfigurarProjeto();
        var membro = ConfigurarMembro(comAcesso: comAcesso, ativo: ativo);

        await Assert.ThrowsAsync<DomainException>(() =>
            CriarService().SalvarAsync(new SalvarVinculoCommand(projeto.Id, membro.Id, 40, null)));
    }

    [Fact]
    public async Task SalvarAsync_ComProjetoInativo_ShouldThrowDomainException()
    {
        var projeto = ConfigurarProjeto(ativo: false);
        var membro = ConfigurarMembro();

        await Assert.ThrowsAsync<DomainException>(() =>
            CriarService().SalvarAsync(new SalvarVinculoCommand(projeto.Id, membro.Id, 40, null)));
    }

    [Fact]
    public async Task SalvarAsync_ComoGestorDeOutroProjeto_ShouldThrowAcessoNegado()
    {
        var projeto = ConfigurarProjeto();
        var membro = ConfigurarMembro();
        var gestorId = Guid.NewGuid();
        _projetoGerenteRepositoryMock.Setup(r => r.ListarProjetosDoGerenteAsync(gestorId, It.IsAny<CancellationToken>())).ReturnsAsync([]);
        _projetoRepositoryMock.Setup(r => r.SearchAsync(It.IsAny<FiltroProjeto>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);

        await Assert.ThrowsAsync<AcessoNegadoException>(() =>
            CriarService(PerfilUsuario.Gestor, gestorId).SalvarAsync(new SalvarVinculoCommand(projeto.Id, membro.Id, 40, null)));
    }

    [Theory]
    [InlineData(ModoDoLote.ColaboradoresEmUmProjeto, 2, 1)]
    [InlineData(ModoDoLote.ColaboradorEmVariosProjetos, 1, 2)]
    public async Task VincularEmLoteAsync_ComQuantidadesIncompativeisComOModo_ShouldThrowDomainException(ModoDoLote modo, int projetos, int parceiros)
    {
        var comando = new VincularEmLoteCommand(
            modo, Enumerable.Range(0, projetos).Select(_ => Guid.NewGuid()).ToList(),
            Enumerable.Range(0, parceiros).Select(_ => Guid.NewGuid()).ToList(), 10, null);

        await Assert.ThrowsAsync<DomainException>(() => CriarService().VincularEmLoteAsync(comando));
    }

    [Fact]
    public async Task VincularEmLoteAsync_ShouldRegistrarErrosPorLinhaECriarOsValidos()
    {
        var projeto = ConfigurarProjeto();
        var valido = ConfigurarMembro();
        var administrativo = ConfigurarMembro(FuncaoParceiro.Administrativo);
        _vinculoRepositoryMock.Setup(r => r.ObterVinculoAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid id, CancellationToken _) => new VinculoDaMatriz(id, projeto.Id, valido.Id, 10, null, 80m, 800m, true, 0m));

        var resultado = await CriarService().VincularEmLoteAsync(new VincularEmLoteCommand(
            ModoDoLote.ColaboradoresEmUmProjeto, [projeto.Id], [valido.Id, administrativo.Id], 10, null));

        Assert.Equal(1, resultado.Criados);
        Assert.Equal(1, resultado.Erros);
        Assert.Equal(0, resultado.JaExistiam);
        _unitOfWorkMock.Verify(u => u.SalvarAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task VincularEmLoteAsync_ComVinculoExistente_ShouldInformarJaExistia()
    {
        var projeto = ConfigurarProjeto();
        var membro = ConfigurarMembro();
        var existente = PlanejamentoProjeto.Create(OrganizacaoId, projeto.Id, membro.Id, 10, 80m);
        _planejamentoRepositoryMock.Setup(r => r.GetDoParceiroNoProjetoAsync(OrganizacaoId, projeto.Id, membro.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existente);

        var resultado = await CriarService().VincularEmLoteAsync(new VincularEmLoteCommand(
            ModoDoLote.ColaboradoresEmUmProjeto, [projeto.Id], [membro.Id], 10, null));

        Assert.Equal(1, resultado.JaExistiam);
        Assert.Equal(0, resultado.Criados);
        _unitOfWorkMock.Verify(u => u.SalvarAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ObterMatrizAsync_ShouldCalcularTotaisEOcultarCustoParaGestor()
    {
        var gestorId = Guid.NewGuid();
        var projetoId = Guid.NewGuid();
        var colaboradorId = Guid.NewGuid();
        _projetoGerenteRepositoryMock.Setup(r => r.ListarProjetosDoGerenteAsync(gestorId, It.IsAny<CancellationToken>())).ReturnsAsync([projetoId]);
        _projetoRepositoryMock.Setup(r => r.SearchAsync(It.IsAny<FiltroProjeto>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
        _vinculoRepositoryMock.Setup(r => r.ObterMatrizAsync(It.IsAny<FiltroDaMatriz>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DadosDaMatriz(
                [new ProjetoDaMatriz(projetoId, "PF00001", "Projeto", Guid.NewGuid(), "Projeto Fechado", true)],
                [new ColaboradorDaMatriz(colaboradorId, "Maria", "Desenvolvedor", 80m)],
                [new VinculoDaMatriz(Guid.NewGuid(), projetoId, colaboradorId, 100, null, 80m, 8000m, true, 60m)]));

        var comoGestor = await CriarService(PerfilUsuario.Gestor, gestorId).ObterMatrizAsync(new BuscarVinculosQuery(null, null, null, null, null));
        var comoAdministrador = await CriarService().ObterMatrizAsync(new BuscarVinculosQuery(null, null, null, null, null));

        Assert.Equal(100, comoGestor.HorasPlanejadasTotais);
        Assert.Equal(60m, comoGestor.HorasRealizadasTotais);
        Assert.Equal(40m, comoGestor.SaldoTotal);
        Assert.Null(comoGestor.Colaboradores[0].CustoHora);
        Assert.Null(comoGestor.Vinculos[0].CustoPlanejado);
        Assert.Equal(8000m, comoAdministrador.Vinculos[0].CustoPlanejado);
        Assert.Equal(80m, comoAdministrador.Colaboradores[0].CustoHora);
    }
}
