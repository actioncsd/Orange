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
        _planejamentoRepositoryMock.Object, _unitOfWorkMock.Object, new FakeTenantContext(OrganizacaoId, parceiroId, perfil), TestMapper.Create());

    private Projeto ConfigurarProjeto()
    {
        var projeto = Projeto.Create(OrganizacaoId, Guid.NewGuid(), "PRJ", "Projeto", "Descrição", _gerenteId, TipoProjeto.Ams, 1000m, 2000m, 10m);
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

    [Fact]
    public async Task CreateAsync_ComCodigoJaUsadoNaOrganizacao_ShouldThrowDomainException()
    {
        var conta = Conta.Create(OrganizacaoId, "11444777000161",
            Domain.ValueObjects.EnderecoContato.Create("Cliente", "Cliente Ltda", "Rua", "Centro", "SP", "01000000", "SP", "c@c.com", "11987654321"));
        var gerente = Parceiro.Create(OrganizacaoId, "Gerente", null, TipoContratoParceiro.CltPj8Horas, FuncaoParceiro.GerenteDeProjetos, 100m);
        var organizacao = Organizacao.Create("11222333000181",
            Domain.ValueObjects.EnderecoContato.Create("Org", "Org Ltda", "Rua", "Centro", "SP", "01000000", "SP", "o@o.com", "11987654321"), 10m);
        _contaRepositoryMock.Setup(r => r.GetByIdAsync(conta.Id, It.IsAny<CancellationToken>())).ReturnsAsync(conta);
        _parceiroRepositoryMock.Setup(r => r.GetByIdAsync(gerente.Id, It.IsAny<CancellationToken>())).ReturnsAsync(gerente);
        _organizacaoRepositoryMock.Setup(r => r.GetByIdAsync(OrganizacaoId, It.IsAny<CancellationToken>())).ReturnsAsync(organizacao);
        _projetoRepositoryMock.Setup(r => r.ExisteComCodigoAsync("PRJ-1", null, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        await Assert.ThrowsAsync<DomainException>(() => CriarService().CreateAsync(
            new CriarProjetoCommand(conta.Id, "PRJ-1", "Projeto", "", gerente.Id, TipoProjeto.Ams, 1000m, 2000m)));

        _projetoRepositoryMock.Verify(r => r.AddAsync(It.IsAny<Projeto>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
