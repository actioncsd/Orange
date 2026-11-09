using ActionOrange.Application.Commands;
using ActionOrange.Application.Ports.Outbound;
using ActionOrange.Application.Services;
using ActionOrange.Domain.Entities;
using ActionOrange.Domain.Enums;
using ActionOrange.Domain.Exceptions;
using ActionOrange.Domain.ValueObjects;
using Moq;
using Xunit;

namespace ActionOrange.Application.Tests.Services;

public class MinhaAreaServiceTests
{
    private readonly Mock<IMinhaAreaRepository> _minhaAreaRepositoryMock = new();
    private readonly Mock<IParceiroRepository> _parceiroRepositoryMock = new();
    private readonly Mock<IProjetoRepository> _projetoRepositoryMock = new();
    private readonly Mock<IPlanejamentoProjetoRepository> _planejamentoRepositoryMock = new();
    private readonly Mock<IApontamentoProjetoRepository> _apontamentoRepositoryMock = new();
    private readonly Mock<IOrganizacaoRepository> _organizacaoRepositoryMock = new();
    private readonly Mock<IDateProvider> _dateProviderMock = new();
    private readonly Mock<IUnitOfWork> _unitOfWorkMock = new();
    private static readonly DateOnly Hoje = new(2026, 9, 15);
    private readonly Guid _usuarioId = Guid.NewGuid();
    private readonly Guid _organizacaoA = Guid.NewGuid();
    private readonly Guid _organizacaoB = Guid.NewGuid();

    public MinhaAreaServiceTests()
    {
        _dateProviderMock.Setup(d => d.Today()).Returns(Hoje);
        _organizacaoRepositoryMock.Setup(r => r.ListarPorIdsAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([Organizacao(_organizacaoA, "Org A"), Organizacao(_organizacaoB, "Org B")]);
    }

    private MinhaAreaService CriarService() => new(
        _minhaAreaRepositoryMock.Object, _parceiroRepositoryMock.Object, _projetoRepositoryMock.Object,
        _planejamentoRepositoryMock.Object, _apontamentoRepositoryMock.Object, _organizacaoRepositoryMock.Object,
        _dateProviderMock.Object, _unitOfWorkMock.Object,
        // A organização ativa da sessão é irrelevante para a área pessoal.
        new FakeTenantContext(Guid.NewGuid(), usuarioId: _usuarioId));

    private static Organizacao Organizacao(Guid id, string nome) => Domain.Entities.Organizacao.Restore(
        id, Cnpj.Create("11444777000161"),
        EnderecoContato.Create(nome, nome, "Rua X", "Centro", "Sao Paulo", "01000000", "SP", "a@a.com", "11987654321"), 10m);

    private Parceiro Vinculo(Guid organizacaoId, TipoContratoParceiro contrato = TipoContratoParceiro.CltPj8Horas, FuncaoParceiro funcao = FuncaoParceiro.Desenvolvedor)
        => Parceiro.Create(organizacaoId, "Consultor", null, contrato, funcao, 50m, PerfilUsuario.Colaborador, _usuarioId);

    private void ConfigurarVinculos(params Parceiro[] vinculos)
        => _parceiroRepositoryMock.Setup(r => r.ListarVinculosAtivosDoUsuarioAsync(_usuarioId, It.IsAny<CancellationToken>())).ReturnsAsync(vinculos);

    private Projeto ConfigurarProjeto(Guid organizacaoId)
    {
        var projeto = Projeto.Create(organizacaoId, Guid.NewGuid(), "PRJ", "Projeto", "Descrição", Guid.NewGuid(), Guid.NewGuid(), null, true, 1000m, 2000m, 10m);
        _projetoRepositoryMock.Setup(r => r.GetByIdIgnorandoTenantAsync(projeto.Id, It.IsAny<CancellationToken>())).ReturnsAsync(projeto);
        return projeto;
    }

    private static RegistrarMeuApontamentoCommand Apontar(Guid projetoId) => new(projetoId, Hoje, "Desenvolvimento", 4m);

    [Fact]
    public async Task RegistrarApontamentoAsync_ShouldUsarOVinculoDoUsuarioNaOrganizacaoDoProjeto()
    {
        var vinculoA = Vinculo(_organizacaoA);
        var vinculoB = Vinculo(_organizacaoB);
        ConfigurarVinculos(vinculoA, vinculoB);
        var projetoB = ConfigurarProjeto(_organizacaoB);
        _planejamentoRepositoryMock.Setup(r => r.GetDoParceiroNoProjetoAsync(_organizacaoB, projetoB.Id, vinculoB.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(PlanejamentoProjeto.Create(_organizacaoB, projetoB.Id, vinculoB.Id, 100, 50m));

        await CriarService().RegistrarApontamentoAsync(Apontar(projetoB.Id));

        _apontamentoRepositoryMock.Verify(r => r.AddAsync(
            It.Is<ApontamentoProjeto>(a => a.ParceiroId == vinculoB.Id && a.OrganizacaoId == _organizacaoB), It.IsAny<CancellationToken>()), Times.Once);
        _unitOfWorkMock.Verify(u => u.SalvarAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task RegistrarApontamentoAsync_EmProjetoDeOrganizacaoSemVinculo_ShouldThrowSemGravar()
    {
        ConfigurarVinculos(Vinculo(_organizacaoA));
        var projetoDeOutraOrganizacao = ConfigurarProjeto(Guid.NewGuid());

        await Assert.ThrowsAsync<DomainException>(() => CriarService().RegistrarApontamentoAsync(Apontar(projetoDeOutraOrganizacao.Id)));

        _apontamentoRepositoryMock.Verify(r => r.AddAsync(It.IsAny<ApontamentoProjeto>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task RegistrarApontamentoAsync_SemAlocacaoAtiva_ShouldThrowDomainException()
    {
        var vinculo = Vinculo(_organizacaoA);
        ConfigurarVinculos(vinculo);
        var projeto = ConfigurarProjeto(_organizacaoA);
        var alocacaoInativa = PlanejamentoProjeto.Create(_organizacaoA, projeto.Id, vinculo.Id, 100, 50m);
        alocacaoInativa.Inativar();
        _planejamentoRepositoryMock.Setup(r => r.GetDoParceiroNoProjetoAsync(_organizacaoA, projeto.Id, vinculo.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(alocacaoInativa);

        await Assert.ThrowsAsync<DomainException>(() => CriarService().RegistrarApontamentoAsync(Apontar(projeto.Id)));
    }

    [Fact]
    public async Task RegistrarApontamentoAsync_ComVinculoAdministrativo_ShouldThrowDomainException()
    {
        ConfigurarVinculos(Vinculo(_organizacaoA, funcao: FuncaoParceiro.Administrativo));
        var projeto = ConfigurarProjeto(_organizacaoA);

        await Assert.ThrowsAsync<DomainException>(() => CriarService().RegistrarApontamentoAsync(Apontar(projeto.Id)));
    }

    [Fact]
    public async Task ObterResumoDoDiaAsync_ShouldCalcularPorOrganizacaoConformeOContratoDeCada()
    {
        ConfigurarVinculos(
            Vinculo(_organizacaoA, TipoContratoParceiro.CltPj8Horas),
            Vinculo(_organizacaoB, TipoContratoParceiro.Estagiario4Horas),
            Vinculo(Guid.NewGuid(), funcao: FuncaoParceiro.Administrativo));
        _minhaAreaRepositoryMock.Setup(r => r.ListarApontamentosAsync(_usuarioId, Hoje, Hoje, It.IsAny<CancellationToken>()))
            .ReturnsAsync([
                new ApontamentoDoUsuario(Guid.NewGuid(), _organizacaoA, "Org A", Guid.NewGuid(), "P1", "Projeto 1", Hoje, "x", 5m),
                new ApontamentoDoUsuario(Guid.NewGuid(), _organizacaoB, "Org B", Guid.NewGuid(), "P2", "Projeto 2", Hoje, "y", 4m),
            ]);

        var resumo = await CriarService().ObterResumoDoDiaAsync(Hoje);

        Assert.Equal(2, resumo.Count);
        var orgA = Assert.Single(resumo, r => r.OrganizacaoId == _organizacaoA);
        var orgB = Assert.Single(resumo, r => r.OrganizacaoId == _organizacaoB);
        Assert.False(orgA.Completo);
        Assert.Equal(8, orgA.HorasContratadas);
        Assert.True(orgB.Completo);
        Assert.Equal("Org B", orgB.OrganizacaoNome);
    }

    [Fact]
    public async Task ListarProjetosAsync_ShouldMarcarVinculosAdministrativosComoSemApontamento()
    {
        _minhaAreaRepositoryMock.Setup(r => r.ListarAlocacoesAtivasAsync(_usuarioId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([
                new AlocacaoDoUsuario(_organizacaoA, "Org A", Guid.NewGuid(), FuncaoParceiro.Desenvolvedor, Guid.NewGuid(), "P1", "Projeto 1", 100, 12m),
                new AlocacaoDoUsuario(_organizacaoB, "Org B", Guid.NewGuid(), FuncaoParceiro.Administrativo, Guid.NewGuid(), "P2", "Projeto 2", 10, 0m),
            ]);

        var projetos = await CriarService().ListarProjetosAsync();

        Assert.True(Assert.Single(projetos, p => p.OrganizacaoId == _organizacaoA).PodeApontar);
        Assert.False(Assert.Single(projetos, p => p.OrganizacaoId == _organizacaoB).PodeApontar);
    }

    [Fact]
    public async Task ListarApontamentosAsync_SemDatas_ShouldConsiderarUltimos30Dias()
    {
        _minhaAreaRepositoryMock.Setup(r => r.ListarApontamentosAsync(_usuarioId, It.IsAny<DateOnly>(), It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        await CriarService().ListarApontamentosAsync(new Queries.ListarMeusApontamentosQuery(null, null));

        _minhaAreaRepositoryMock.Verify(r => r.ListarApontamentosAsync(_usuarioId, Hoje.AddDays(-29), Hoje, It.IsAny<CancellationToken>()), Times.Once);
    }
}
