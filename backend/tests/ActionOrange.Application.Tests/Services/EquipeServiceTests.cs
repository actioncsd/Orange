using ActionOrange.Application.Commands;
using ActionOrange.Application.Ports.Outbound;
using ActionOrange.Application.Services;
using ActionOrange.Domain.Entities;
using ActionOrange.Domain.Enums;
using ActionOrange.Domain.Exceptions;
using Moq;
using Xunit;

namespace ActionOrange.Application.Tests.Services;

public class EquipeServiceTests
{
    private readonly Mock<IParceiroRepository> _parceiroRepositoryMock = new();
    private readonly Mock<IProjetoRepository> _projetoRepositoryMock = new();
    private readonly Mock<IUsuarioRepository> _usuarioRepositoryMock = new();
    private readonly Mock<ISessaoAutenticada> _sessaoMock = new();
    private readonly Mock<IUnitOfWork> _unitOfWorkMock = new();
    private static readonly Guid OrganizacaoId = Guid.NewGuid();
    private readonly Guid _usuarioLogado = Guid.NewGuid();

    public EquipeServiceTests()
    {
        _parceiroRepositoryMock.Setup(r => r.GetMembroAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid id, CancellationToken _) => new MembroDaOrganizacao(
                id, Guid.NewGuid(), "Membro", "membro@action.com", null, PerfilUsuario.Colaborador, FuncaoParceiro.Qa,
                TipoContratoParceiro.CltPj8Horas, 10m, true, DateTime.UtcNow));
    }

    private EquipeService CriarService() => new(
        _parceiroRepositoryMock.Object, _projetoRepositoryMock.Object, _usuarioRepositoryMock.Object, _sessaoMock.Object,
        _unitOfWorkMock.Object, new FakeTenantContext(OrganizacaoId, usuarioId: _usuarioLogado));

    private Parceiro ConfigurarMembro(
        PerfilUsuario perfil, FuncaoParceiro funcao = FuncaoParceiro.Desenvolvedor, Guid? usuarioId = null, bool comAcesso = true)
    {
        var membro = Parceiro.Create(
            OrganizacaoId, "Membro", null, TipoContratoParceiro.CltPj8Horas, funcao, 50m, perfil,
            comAcesso ? usuarioId ?? Guid.NewGuid() : null);
        _parceiroRepositoryMock.Setup(r => r.GetByIdAsync(membro.Id, It.IsAny<CancellationToken>())).ReturnsAsync(membro);
        return membro;
    }

    private void ConfigurarAdministradoresAtivos(int quantidade)
        => _parceiroRepositoryMock.Setup(r => r.ContarAdministradoresAtivosAsync(It.IsAny<CancellationToken>())).ReturnsAsync(quantidade);

    private static AtualizarMembroCommand Comando(PerfilUsuario perfil, FuncaoParceiro funcao = FuncaoParceiro.Desenvolvedor)
        => new(perfil, funcao, TipoContratoParceiro.Estagiario6Horas, 35m);

    [Fact]
    public async Task AtualizarAsync_ShouldAplicarCondicoesESalvar()
    {
        var membro = ConfigurarMembro(PerfilUsuario.Colaborador);

        await CriarService().AtualizarAsync(membro.Id, Comando(PerfilUsuario.Gestor, FuncaoParceiro.GerenteDeProjetos));

        Assert.Equal(PerfilUsuario.Gestor, membro.Perfil);
        Assert.Equal(FuncaoParceiro.GerenteDeProjetos, membro.Funcao);
        Assert.Equal(35m, membro.CustoHora);
        _unitOfWorkMock.Verify(u => u.SalvarAsync(It.IsAny<CancellationToken>()), Times.Once);
        _sessaoMock.Verify(s => s.EntrarAsync(It.IsAny<Usuario>(), It.IsAny<Parceiro>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task AtualizarAsync_RebaixandoUnicoAdministrador_ShouldThrowDomainExceptionSemSalvar()
    {
        var administrador = ConfigurarMembro(PerfilUsuario.Administrador, FuncaoParceiro.Administrativo);
        ConfigurarAdministradoresAtivos(1);

        await Assert.ThrowsAsync<DomainException>(() => CriarService().AtualizarAsync(administrador.Id, Comando(PerfilUsuario.Gestor)));

        Assert.Equal(PerfilUsuario.Administrador, administrador.Perfil);
        _unitOfWorkMock.Verify(u => u.SalvarAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task AtualizarAsync_RebaixandoAdministradorSemAcesso_ShouldPermitirMesmoSemOutroAdministrador()
    {
        // Parceiro legado sem login não conta como Administrador ativo da organização.
        var legado = ConfigurarMembro(PerfilUsuario.Administrador, comAcesso: false);
        ConfigurarAdministradoresAtivos(0);

        await CriarService().AtualizarAsync(legado.Id, Comando(PerfilUsuario.Colaborador));

        Assert.Equal(PerfilUsuario.Colaborador, legado.Perfil);
    }

    [Fact]
    public async Task AtualizarAsync_RebaixandoASiMesmoComOutroAdministrador_ShouldReabrirASessaoComONovoPerfil()
    {
        var eu = ConfigurarMembro(PerfilUsuario.Administrador, FuncaoParceiro.Administrativo, usuarioId: _usuarioLogado);
        var usuario = Usuario.Create("Eu", "eu@action.com", "hash");
        _usuarioRepositoryMock.Setup(r => r.GetByIdAsync(_usuarioLogado, It.IsAny<CancellationToken>())).ReturnsAsync(usuario);
        ConfigurarAdministradoresAtivos(2);

        await CriarService().AtualizarAsync(eu.Id, Comando(PerfilUsuario.Colaborador, FuncaoParceiro.Administrativo));

        _sessaoMock.Verify(s => s.EntrarAsync(usuario, It.Is<Parceiro>(p => p.Perfil == PerfilUsuario.Colaborador), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task AtualizarAsync_TirandoFuncaoDeGerenteComProjetoAtivo_ShouldThrowDomainException()
    {
        var gerente = ConfigurarMembro(PerfilUsuario.Gestor, FuncaoParceiro.GerenteDeProjetos);
        _projetoRepositoryMock.Setup(r => r.ExisteAtivoComGerenteAsync(gerente.Id, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        await Assert.ThrowsAsync<DomainException>(() => CriarService().AtualizarAsync(gerente.Id, Comando(PerfilUsuario.Gestor, FuncaoParceiro.Qa)));

        Assert.Equal(FuncaoParceiro.GerenteDeProjetos, gerente.Funcao);
    }

    [Fact]
    public async Task InativarAsync_UnicoAdministrador_ShouldThrowDomainException()
    {
        var administrador = ConfigurarMembro(PerfilUsuario.Administrador, FuncaoParceiro.Administrativo);
        ConfigurarAdministradoresAtivos(1);

        await Assert.ThrowsAsync<DomainException>(() => CriarService().InativarAsync(administrador.Id));

        Assert.True(administrador.Ativo);
    }

    [Fact]
    public async Task InativarAsync_OProprioAcesso_ShouldThrowDomainException()
    {
        var eu = ConfigurarMembro(PerfilUsuario.Administrador, FuncaoParceiro.Administrativo, usuarioId: _usuarioLogado);
        ConfigurarAdministradoresAtivos(3);

        await Assert.ThrowsAsync<DomainException>(() => CriarService().InativarAsync(eu.Id));

        Assert.True(eu.Ativo);
    }

    [Fact]
    public async Task InativarAsync_ColaboradorDaOrganizacao_ShouldInativarESalvar()
    {
        var colaborador = ConfigurarMembro(PerfilUsuario.Colaborador);

        await CriarService().InativarAsync(colaborador.Id);

        Assert.False(colaborador.Ativo);
        _unitOfWorkMock.Verify(u => u.SalvarAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task InativarAsync_GerenteDeProjetoAtivo_ShouldThrowDomainExceptionSemSalvar()
    {
        var gerente = ConfigurarMembro(PerfilUsuario.Gestor, FuncaoParceiro.GerenteDeProjetos);
        _projetoRepositoryMock.Setup(r => r.ExisteAtivoComGerenteAsync(gerente.Id, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var excecao = await Assert.ThrowsAsync<DomainException>(() => CriarService().InativarAsync(gerente.Id));

        Assert.Contains("gerente de projetos ativos", excecao.Message);
        Assert.True(gerente.Ativo);
        _unitOfWorkMock.Verify(u => u.SalvarAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task InativarAsync_GerenteSemProjetoAtivo_ShouldInativar()
    {
        var gerente = ConfigurarMembro(PerfilUsuario.Gestor, FuncaoParceiro.GerenteDeProjetos);

        await CriarService().InativarAsync(gerente.Id);

        Assert.False(gerente.Ativo);
    }

    [Fact]
    public async Task InativarAsync_MembroInexistenteOuDeOutraOrganizacao_ShouldThrowRecursoNaoEncontrado()
    {
        await Assert.ThrowsAsync<RecursoNaoEncontradoException>(() => CriarService().InativarAsync(Guid.NewGuid()));
    }
}
