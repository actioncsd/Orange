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

public class ProjetoServiceTests
{
    private readonly Mock<IProjetoRepository> _projetoRepositoryMock = new();
    private readonly Mock<IContaRepository> _contaRepositoryMock = new();
    private readonly Mock<IOrganizacaoRepository> _organizacaoRepositoryMock = new();
    private readonly Mock<IParceiroRepository> _parceiroRepositoryMock = new();
    private readonly Mock<IPlanejamentoProjetoRepository> _planejamentoRepositoryMock = new();
    private readonly Mock<ITipoDeProjetoRepository> _tipoDeProjetoRepositoryMock = new();
    private readonly Mock<ITipoGerenteRepository> _tipoGerenteRepositoryMock = new();
    private readonly Mock<IProjetoGerenteRepository> _projetoGerenteRepositoryMock = new();
    private readonly Mock<IArquivoPropostaRepository> _arquivoPropostaRepositoryMock = new();
    private readonly Mock<IUnitOfWork> _unitOfWorkMock = new();
    private static readonly Guid OrganizacaoId = Guid.NewGuid();
    private readonly Guid _gerenteId = Guid.NewGuid();

    public ProjetoServiceTests()
    {
        _projetoRepositoryMock.Setup(r => r.SearchAsync(It.IsAny<FiltroProjeto>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
        _planejamentoRepositoryMock.Setup(r => r.ListarEquipeAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid projetoId, CancellationToken _) => []);
    }

    private ProjetoService CriarService(PerfilUsuario perfil = PerfilUsuario.Administrador, Guid? parceiroId = null) => new(
        _projetoRepositoryMock.Object, _contaRepositoryMock.Object, _organizacaoRepositoryMock.Object, _parceiroRepositoryMock.Object,
        _planejamentoRepositoryMock.Object, _tipoDeProjetoRepositoryMock.Object, _tipoGerenteRepositoryMock.Object,
        _projetoGerenteRepositoryMock.Object, _arquivoPropostaRepositoryMock.Object, _unitOfWorkMock.Object, new FakeTenantContext(OrganizacaoId, parceiroId, perfil), TestMapper.Create());

    private Projeto ConfigurarProjeto()
    {
        var projeto = Projeto.Create(OrganizacaoId, Guid.NewGuid(), "PRJ", "Projeto", "Descrição", _gerenteId, Guid.NewGuid(), null, true, 1000m, 2000m, 10m);
        _projetoRepositoryMock.Setup(r => r.GetByIdAsync(projeto.Id, It.IsAny<CancellationToken>())).ReturnsAsync(projeto);
        return projeto;
    }

    private Parceiro ConfigurarMembro(bool comAcesso = true, bool ativo = true)
    {
        var membro = Parceiro.Create(
            OrganizacaoId, "Membro", null, TipoContratoParceiro.CltPj8Horas, FuncaoParceiro.Desenvolvedor, 80m,
            PerfilUsuario.Colaborador, comAcesso ? Guid.NewGuid() : null);
        if (!ativo) membro.Inativar();
        _parceiroRepositoryMock.Setup(r => r.GetByIdAsync(membro.Id, It.IsAny<CancellationToken>())).ReturnsAsync(membro);
        return membro;
    }

    [Fact]
    public async Task SearchAsync_ComoGestor_ShouldFiltrarPelosProjetosQueGerencia()
    {
        await CriarService(PerfilUsuario.Gestor, _gerenteId).SearchAsync(new BuscarProjetosQuery(null, null, true));

        _projetoRepositoryMock.Verify(r => r.SearchAsync(
            It.Is<FiltroProjeto>(f => f.GerenteResponsavelId == _gerenteId && f.Ativo == true), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task SearchAsync_ComoColaborador_ShouldRetornarVazioSemConsultar()
    {
        var projetos = await CriarService(PerfilUsuario.Colaborador, Guid.NewGuid()).SearchAsync(new BuscarProjetosQuery(null, null, null));

        Assert.Empty(projetos);
        _projetoRepositoryMock.Verify(r => r.SearchAsync(It.IsAny<FiltroProjeto>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ListarEquipeAsync_ComoGestorDeOutroProjeto_ShouldThrowAcessoNegado()
    {
        var projeto = ConfigurarProjeto();

        await Assert.ThrowsAsync<AcessoNegadoException>(() =>
            CriarService(PerfilUsuario.Gestor, parceiroId: Guid.NewGuid()).ListarEquipeAsync(projeto.Id));
    }

    [Fact]
    public async Task ListarEquipeAsync_ComoGerenteResponsavel_ShouldListar()
    {
        var projeto = ConfigurarProjeto();

        var equipe = await CriarService(PerfilUsuario.Gestor, _gerenteId).ListarEquipeAsync(projeto.Id);

        Assert.Empty(equipe);
    }

    [Fact]
    public async Task ListarEquipeAsync_ProjetoDeOutraOrganizacao_ShouldThrowRecursoNaoEncontrado()
    {
        await Assert.ThrowsAsync<RecursoNaoEncontradoException>(() => CriarService().ListarEquipeAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task AdicionarNaEquipeAsync_ComMembroValido_ShouldCriarAlocacaoComCustoDoMembro()
    {
        var projeto = ConfigurarProjeto();
        var membro = ConfigurarMembro();
        PlanejamentoProjeto? criada = null;
        _planejamentoRepositoryMock.Setup(r => r.AddAsync(It.IsAny<PlanejamentoProjeto>(), It.IsAny<CancellationToken>()))
            .Callback<PlanejamentoProjeto, CancellationToken>((p, _) => criada = p);
        _planejamentoRepositoryMock.Setup(r => r.ListarEquipeAsync(projeto.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => [new AlocacaoDaEquipe(
                criada!.Id, projeto.Id, membro.Id, "Membro", "m@a.com", membro.Funcao, membro.Perfil, true, true, 80m, 40, null,
                criada.CustoParceiroProjeto, true, 0m)]);

        var dto = await CriarService(PerfilUsuario.Gestor, _gerenteId)
            .AdicionarNaEquipeAsync(projeto.Id, new AdicionarNaEquipeCommand(membro.Id, 40, null));

        Assert.NotNull(criada);
        Assert.Equal(3200m, criada.CustoParceiroProjeto);
        Assert.Equal(80m, dto.CustoHoraEfetivo);
        _unitOfWorkMock.Verify(u => u.SalvarAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData(false, true, false)]
    [InlineData(true, false, false)]
    [InlineData(true, true, true)]
    public async Task AdicionarNaEquipeAsync_SemAcessoInativoOuJaAlocado_ShouldThrowDomainException(bool comAcesso, bool ativo, bool jaAlocado)
    {
        var projeto = ConfigurarProjeto();
        var membro = ConfigurarMembro(comAcesso, ativo);
        _planejamentoRepositoryMock.Setup(r => r.ExisteDoParceiroNoProjetoAsync(projeto.Id, membro.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(jaAlocado);

        await Assert.ThrowsAsync<DomainException>(() =>
            CriarService().AdicionarNaEquipeAsync(projeto.Id, new AdicionarNaEquipeCommand(membro.Id, 40, null)));

        _planejamentoRepositoryMock.Verify(r => r.AddAsync(It.IsAny<PlanejamentoProjeto>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task AtualizarAlocacaoAsync_DeOutroProjeto_ShouldThrowRecursoNaoEncontrado()
    {
        var projeto = ConfigurarProjeto();
        var alocacaoDeOutroProjeto = PlanejamentoProjeto.Create(OrganizacaoId, Guid.NewGuid(), Guid.NewGuid(), 10, 50m);
        _planejamentoRepositoryMock.Setup(r => r.GetByIdAsync(alocacaoDeOutroProjeto.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(alocacaoDeOutroProjeto);

        await Assert.ThrowsAsync<RecursoNaoEncontradoException>(() =>
            CriarService().AtualizarAlocacaoAsync(projeto.Id, alocacaoDeOutroProjeto.Id, new AtualizarAlocacaoCommand(20, null)));
    }

    private static Conta NovaConta() => Conta.Create(OrganizacaoId, "11444777000161",
        Domain.ValueObjects.EnderecoContato.Create("Cliente", "Cliente Ltda", "Rua", "Centro", "SP", "01000000", "SP", "c@c.com", "11987654321"));

    private Parceiro NovoGerente()
    {
        var gerente = Parceiro.Create(OrganizacaoId, "Gerente", null, TipoContratoParceiro.CltPj8Horas, FuncaoParceiro.GerenteDeProjetos, 100m);
        _parceiroRepositoryMock.Setup(r => r.GetByIdAsync(gerente.Id, It.IsAny<CancellationToken>())).ReturnsAsync(gerente);
        return gerente;
    }

    private TipoDeProjeto ConfigurarTipo(bool controlaCustoEVenda, params (Guid TipoGerenteId, bool Obrigatorio)[] gerentes)
    {
        var tipo = TipoDeProjeto.Create(OrganizacaoId, "Projeto Fechado", "PF", controlaCustoEVenda, gerentes);
        _tipoDeProjetoRepositoryMock.Setup(r => r.GetByIdAsync(tipo.Id, It.IsAny<CancellationToken>())).ReturnsAsync(tipo);
        return tipo;
    }

    private Conta ConfigurarContaEOrganizacao()
    {
        var conta = NovaConta();
        var organizacao = Organizacao.Create("11222333000181",
            Domain.ValueObjects.EnderecoContato.Create("Org", "Org Ltda", "Rua", "Centro", "SP", "01000000", "SP", "o@o.com", "11987654321"), 10m);
        _contaRepositoryMock.Setup(r => r.GetByIdAsync(conta.Id, It.IsAny<CancellationToken>())).ReturnsAsync(conta);
        _organizacaoRepositoryMock.Setup(r => r.GetByIdAsync(OrganizacaoId, It.IsAny<CancellationToken>())).ReturnsAsync(organizacao);
        return conta;
    }

    [Fact]
    public async Task CreateAsync_ComCodigoJaUsadoNaOrganizacao_ShouldThrowCampoInvalido()
    {
        var conta = ConfigurarContaEOrganizacao();
        var gerente = NovoGerente();
        var tipoGerenteId = Guid.NewGuid();
        var tipo = ConfigurarTipo(true, (tipoGerenteId, true));
        _projetoRepositoryMock.Setup(r => r.ExisteComCodigoAsync("PRJ-1", null, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var excecao = await Assert.ThrowsAsync<CampoInvalidoException>(() => CriarService().CreateAsync(
            new CriarProjetoCommand(conta.Id, "PRJ-1", "Projeto", "", tipo.Id, null, 1000m, 2000m, [new GerenteDoProjetoInput(tipoGerenteId, gerente.Id)])));

        Assert.Equal("CodigoProjeto", excecao.Campo);
        _projetoRepositoryMock.Verify(r => r.AddAsync(It.IsAny<Projeto>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_ComVariosGerentes_ShouldCriarVinculosERegistrarSequenciaDoTipo()
    {
        var conta = ConfigurarContaEOrganizacao();
        var principal = NovoGerente();
        var tecnico = NovoGerente();
        var tipoPrincipal = Guid.NewGuid();
        var tipoTecnico = Guid.NewGuid();
        var tipo = ConfigurarTipo(true, (tipoPrincipal, true), (tipoTecnico, false));

        var dto = await CriarService().CreateAsync(new CriarProjetoCommand(
            conta.Id, "PF00007", "Projeto", "", tipo.Id, "PROP-1", 1000m, 2000m,
            [new GerenteDoProjetoInput(tipoTecnico, tecnico.Id), new GerenteDoProjetoInput(tipoPrincipal, principal.Id)]));

        Assert.Equal(principal.Id, dto.GerenteResponsavelId);
        Assert.Equal("PROP-1", dto.CodigoProposta);
        Assert.Equal(7, tipo.UltimoNumero);
        _projetoGerenteRepositoryMock.Verify(r => r.AddAsync(It.IsAny<ProjetoGerente>(), It.IsAny<CancellationToken>()), Times.Exactly(2));
        _unitOfWorkMock.Verify(u => u.SalvarAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_SemGerenteObrigatorio_ShouldThrowCampoInvalido()
    {
        var conta = ConfigurarContaEOrganizacao();
        var gerente = NovoGerente();
        var tipoObrigatorio = Guid.NewGuid();
        var tipoOpcional = Guid.NewGuid();
        var tipo = ConfigurarTipo(true, (tipoObrigatorio, true), (tipoOpcional, false));
        _tipoGerenteRepositoryMock.Setup(r => r.GetByIdAsync(tipoObrigatorio, It.IsAny<CancellationToken>()))
            .ReturnsAsync(TipoGerente.Create(OrganizacaoId, "Gerente de Projeto"));

        var excecao = await Assert.ThrowsAsync<CampoInvalidoException>(() => CriarService().CreateAsync(new CriarProjetoCommand(
            conta.Id, "PF00001", "Projeto", "", tipo.Id, null, 1000m, 2000m, [new GerenteDoProjetoInput(tipoOpcional, gerente.Id)])));

        Assert.Equal("Gerentes", excecao.Campo);
    }

    [Fact]
    public async Task CreateAsync_ComTipoQueNaoControlaCustoEVenda_ShouldIgnorarValores()
    {
        var conta = ConfigurarContaEOrganizacao();
        var gerente = NovoGerente();
        var tipoGerenteId = Guid.NewGuid();
        var tipo = ConfigurarTipo(false, (tipoGerenteId, true));

        var dto = await CriarService().CreateAsync(new CriarProjetoCommand(
            conta.Id, "AMS-1", "Projeto", "", tipo.Id, null, 1000m, 2000m, [new GerenteDoProjetoInput(tipoGerenteId, gerente.Id)]));

        Assert.False(dto.ControlaCustoEVenda);
        Assert.Null(dto.CustoComercialPlanejado);
        Assert.Null(dto.ValorVenda);
        Assert.Null(dto.MargemPlanejada);
    }

    [Fact]
    public async Task CreateAsync_ComTipoQueControlaCustoEVendaSemValores_ShouldThrowCampoInvalido()
    {
        var conta = ConfigurarContaEOrganizacao();
        var gerente = NovoGerente();
        var tipoGerenteId = Guid.NewGuid();
        var tipo = ConfigurarTipo(true, (tipoGerenteId, true));

        var excecao = await Assert.ThrowsAsync<CampoInvalidoException>(() => CriarService().CreateAsync(new CriarProjetoCommand(
            conta.Id, "PF-1", "Projeto", "", tipo.Id, null, null, null, [new GerenteDoProjetoInput(tipoGerenteId, gerente.Id)])));

        Assert.Equal("CustoComercialPlanejado", excecao.Campo);
    }

    [Fact]
    public async Task ListarEquipeAsync_ComoGestorQueEGerenteSecundario_ShouldListar()
    {
        var projeto = ConfigurarProjeto();
        var outroGestor = Guid.NewGuid();
        _projetoGerenteRepositoryMock.Setup(r => r.ParceiroEhGerenteAsync(projeto.Id, outroGestor, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var equipe = await CriarService(PerfilUsuario.Gestor, outroGestor).ListarEquipeAsync(projeto.Id);

        Assert.Empty(equipe);
    }

    [Fact]
    public async Task EnviarPropostaAsync_ComoGestorDeOutroProjeto_ShouldThrowAcessoNegado()
    {
        var projeto = ConfigurarProjeto();

        await Assert.ThrowsAsync<AcessoNegadoException>(() =>
            CriarService(PerfilUsuario.Gestor, Guid.NewGuid()).EnviarPropostaAsync(projeto.Id, "proposta.pdf", [1, 2, 3]));
    }

    [Fact]
    public async Task EnviarPropostaAsync_ComFormatoNaoAceito_ShouldThrowCampoInvalido()
    {
        var projeto = ConfigurarProjeto();

        var excecao = await Assert.ThrowsAsync<CampoInvalidoException>(() =>
            CriarService().EnviarPropostaAsync(projeto.Id, "proposta.exe", [1, 2, 3]));

        Assert.Equal("Arquivo", excecao.Campo);
        _arquivoPropostaRepositoryMock.Verify(r => r.AddAsync(It.IsAny<ArquivoProposta>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task EnviarPropostaAsync_ComArquivoValido_ShouldGravarComTipoDeConteudo()
    {
        var projeto = ConfigurarProjeto();

        var dto = await CriarService().EnviarPropostaAsync(projeto.Id, "proposta.pdf", [1, 2, 3]);

        Assert.Equal("application/pdf", dto.ContentType);
        Assert.Equal(3, dto.Tamanho);
        _arquivoPropostaRepositoryMock.Verify(r => r.AddAsync(It.IsAny<ArquivoProposta>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    private Parceiro NovoGerenteInativo()
    {
        var gerente = NovoGerente();
        gerente.Inativar();
        return gerente;
    }

    /// <summary>Projeto existente cujo gerente do tipo informado é <paramref name="gerenteAtual"/>.</summary>
    private (Projeto Projeto, Conta Conta) ConfigurarProjetoComGerente(TipoDeProjeto tipo, Guid tipoGerenteId, Parceiro gerenteAtual)
    {
        var conta = ConfigurarContaEOrganizacao();
        var projeto = Projeto.Create(OrganizacaoId, conta.Id, "PF00001", "Projeto", "", gerenteAtual.Id, tipo.Id, null, true, 1000m, 2000m, 10m);
        _projetoRepositoryMock.Setup(r => r.GetByIdAsync(projeto.Id, It.IsAny<CancellationToken>())).ReturnsAsync(projeto);
        _projetoGerenteRepositoryMock.Setup(r => r.ListarDoProjetoAsync(projeto.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync([ProjetoGerente.Create(OrganizacaoId, projeto.Id, tipoGerenteId, gerenteAtual.Id)]);
        _arquivoPropostaRepositoryMock.Setup(r => r.ListarMetadadosAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        return (projeto, conta);
    }

    private static AtualizarProjetoCommand Atualizacao(TipoDeProjeto tipo, Guid tipoGerenteId, Guid parceiroId)
        => new("PF00001", "Projeto", "", tipo.Id, null, 1000m, 2000m, [new GerenteDoProjetoInput(tipoGerenteId, parceiroId)]);

    [Fact]
    public async Task CreateAsync_ComGerenteInativo_ShouldThrowCampoInvalidoSemCriar()
    {
        var conta = ConfigurarContaEOrganizacao();
        var inativo = NovoGerenteInativo();
        var tipoGerenteId = Guid.NewGuid();
        var tipo = ConfigurarTipo(true, (tipoGerenteId, true));

        var excecao = await Assert.ThrowsAsync<CampoInvalidoException>(() => CriarService().CreateAsync(new CriarProjetoCommand(
            conta.Id, "PF00001", "Projeto", "", tipo.Id, null, 1000m, 2000m, [new GerenteDoProjetoInput(tipoGerenteId, inativo.Id)])));

        Assert.Equal("Gerentes", excecao.Campo);
        _projetoRepositoryMock.Verify(r => r.AddAsync(It.IsAny<Projeto>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task UpdateAsync_MantendoOGerenteAtualInativo_ShouldSalvar()
    {
        var tipoGerenteId = Guid.NewGuid();
        var tipo = ConfigurarTipo(true, (tipoGerenteId, true));
        var inativo = NovoGerenteInativo();
        var (projeto, _) = ConfigurarProjetoComGerente(tipo, tipoGerenteId, inativo);

        await CriarService().UpdateAsync(projeto.Id, Atualizacao(tipo, tipoGerenteId, inativo.Id));

        _unitOfWorkMock.Verify(u => u.SalvarAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UpdateAsync_EscolhendoUmGerenteInativoQueNaoEraOAtual_ShouldThrowCampoInvalidoSemSalvar()
    {
        var tipoGerenteId = Guid.NewGuid();
        var tipo = ConfigurarTipo(true, (tipoGerenteId, true));
        var atual = NovoGerente();
        var inativo = NovoGerenteInativo();
        var (projeto, _) = ConfigurarProjetoComGerente(tipo, tipoGerenteId, atual);

        var excecao = await Assert.ThrowsAsync<CampoInvalidoException>(() =>
            CriarService().UpdateAsync(projeto.Id, Atualizacao(tipo, tipoGerenteId, inativo.Id)));

        Assert.Equal("Gerentes", excecao.Campo);
        _unitOfWorkMock.Verify(u => u.SalvarAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task UpdateAsync_MovendoOGerenteInativoParaOutroTipoDeGerente_ShouldThrowCampoInvalido()
    {
        var tipoPrincipal = Guid.NewGuid();
        var tipoTecnico = Guid.NewGuid();
        var tipo = ConfigurarTipo(true, (tipoPrincipal, false), (tipoTecnico, false));
        var inativo = NovoGerenteInativo();
        var (projeto, _) = ConfigurarProjetoComGerente(tipo, tipoPrincipal, inativo);

        await Assert.ThrowsAsync<CampoInvalidoException>(() =>
            CriarService().UpdateAsync(projeto.Id, Atualizacao(tipo, tipoTecnico, inativo.Id)));
    }

    [Fact]
    public async Task UpdateAsync_TrocandoParaTipoSemControleDeCustoEVenda_ShouldOcultarNoDtoEPreservarValoresGravados()
    {
        var tipoGerenteId = Guid.NewGuid();
        var tipoControla = ConfigurarTipo(true, (tipoGerenteId, true));
        var tipoSemControle = ConfigurarTipo(false, (tipoGerenteId, true));
        var atual = NovoGerente();
        var (projeto, _) = ConfigurarProjetoComGerente(tipoControla, tipoGerenteId, atual);

        var dto = await CriarService().UpdateAsync(projeto.Id,
            new AtualizarProjetoCommand("AMS-1", "Projeto", "", tipoSemControle.Id, null, null, null, [new GerenteDoProjetoInput(tipoGerenteId, atual.Id)]));

        Assert.False(dto.ControlaCustoEVenda);
        Assert.Null(dto.CustoComercialPlanejado);
        Assert.Null(dto.MargemPlanejada);
        Assert.Equal(1000m, projeto.CustoComercialPlanejado);
        Assert.Equal(2000m, projeto.ValorVenda);
    }
}

