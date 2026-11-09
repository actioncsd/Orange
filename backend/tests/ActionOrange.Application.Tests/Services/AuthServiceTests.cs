using ActionOrange.Application.Commands;
using ActionOrange.Application.Ports.Outbound;
using ActionOrange.Application.Queries;
using ActionOrange.Application.Services;
using ActionOrange.Domain.Entities;
using ActionOrange.Domain.Enums;
using ActionOrange.Domain.Exceptions;
using ActionOrange.Domain.ValueObjects;
using Moq;
using Xunit;

namespace ActionOrange.Application.Tests.Services;

public class AuthServiceTests
{
    private readonly Mock<IUsuarioRepository> _usuarioRepositoryMock = new();
    private readonly Mock<IOrganizacaoRepository> _organizacaoRepositoryMock = new();
    private readonly Mock<IParceiroRepository> _parceiroRepositoryMock = new();
    private readonly Mock<IPasswordHasher> _passwordHasherMock = new();
    private readonly Mock<ISessaoAutenticada> _sessaoMock = new();
    private readonly Mock<IUnitOfWork> _unitOfWorkMock = new();
    private FakeTenantContext _tenantContext = new();

    public AuthServiceTests()
    {
        _parceiroRepositoryMock
            .Setup(r => r.ListarVinculosAtivosDoUsuarioAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        _organizacaoRepositoryMock
            .Setup(r => r.ListarPorIdsAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyCollection<Guid> ids, CancellationToken _) => ids.Select(OrganizacaoComId).ToList());
    }

    private AuthService CriarService() => new(
        _usuarioRepositoryMock.Object, _organizacaoRepositoryMock.Object, _parceiroRepositoryMock.Object,
        _passwordHasherMock.Object, _sessaoMock.Object, _unitOfWorkMock.Object, _tenantContext, TestMapper.Create());

    private static CadastrarOrganizacaoCommand ComandoCadastro(string emailAdministrador = "admin@action.com", string senha = "SenhaForte123") => new(
        "11444777000161", "Action", "Admin", emailAdministrador, senha);

    private static Organizacao OrganizacaoComId(Guid id) => Organizacao.Restore(
        id, Cnpj.Create("11444777000161"),
        EnderecoContato.Create($"Org {id.ToString()[..4]}", "Org Ltda", "Rua X", "Centro", "Sao Paulo", "01000000", "SP", "a@a.com", "11987654321"),
        10m);

    private Usuario ConfigurarUsuarioComSenhaValida(Usuario? usuario = null)
    {
        usuario ??= Usuario.Create("Fulano", "fulano@action.com", "hash-salvo");
        _usuarioRepositoryMock.Setup(r => r.GetByEmailAsync(usuario.Email.Value, It.IsAny<CancellationToken>())).ReturnsAsync(usuario);
        _passwordHasherMock.Setup(p => p.Verify("SenhaForte123", "hash-salvo")).Returns(true);
        return usuario;
    }

    private Usuario ConfigurarUsuarioDaSessao(Guid? organizacaoAtiva = null)
    {
        var usuario = Usuario.Create("Fulano", "fulano@action.com", "hash-salvo");
        _usuarioRepositoryMock.Setup(r => r.GetByIdAsync(usuario.Id, It.IsAny<CancellationToken>())).ReturnsAsync(usuario);
        _tenantContext = new FakeTenantContext(organizacaoAtiva ?? Guid.Empty, usuarioId: usuario.Id);
        return usuario;
    }

    private void ConfigurarVinculos(Usuario usuario, params Parceiro[] vinculos)
        => _parceiroRepositoryMock
            .Setup(r => r.ListarVinculosAtivosDoUsuarioAsync(usuario.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(vinculos);

    private static Parceiro Membro(Usuario usuario, PerfilUsuario perfil) => Parceiro.Create(
        Guid.NewGuid(), usuario.Nome, cpf: null, TipoContratoParceiro.CltPj8Horas, FuncaoParceiro.Desenvolvedor, 0m, perfil, usuario.Id);

    [Fact]
    public async Task LoginAsync_ComVinculo_ShouldAbrirSessaoNaOrganizacaoDoVinculo()
    {
        var usuario = ConfigurarUsuarioComSenhaValida();
        var membro = Membro(usuario, PerfilUsuario.Gestor);
        ConfigurarVinculos(usuario, membro);

        var resultado = await CriarService().LoginAsync(new LoginCommand("fulano@action.com", "SenhaForte123"));

        Assert.Equal("Gestor", resultado.Usuario.Perfil);
        Assert.Equal(membro.OrganizacaoId, resultado.Usuario.OrganizacaoId);
        Assert.Equal(membro.Id, resultado.Usuario.ParceiroId);
        Assert.Equal(membro.OrganizacaoId, Assert.Single(resultado.Organizacoes).Id);
        _sessaoMock.Verify(s => s.EntrarAsync(usuario, membro, It.IsAny<CancellationToken>()), Times.Once);
        Assert.Equal(membro.OrganizacaoId, usuario.UltimaOrganizacaoId);
    }

    [Fact]
    public async Task LoginAsync_ComVariosVinculos_ShouldPriorizarUltimaOrganizacaoEListarTodas()
    {
        var usuario = ConfigurarUsuarioComSenhaValida();
        var primeiro = Membro(usuario, PerfilUsuario.Administrador);
        var ultimoAcessado = Membro(usuario, PerfilUsuario.Colaborador);
        usuario.RegistrarAcesso(ultimoAcessado.OrganizacaoId);
        ConfigurarVinculos(usuario, primeiro, ultimoAcessado);

        var resultado = await CriarService().LoginAsync(new LoginCommand("fulano@action.com", "SenhaForte123"));

        Assert.Equal(ultimoAcessado.OrganizacaoId, resultado.Usuario.OrganizacaoId);
        Assert.Equal("Colaborador", resultado.Usuario.Perfil);
        Assert.Equal(2, resultado.Organizacoes.Count);
        _unitOfWorkMock.Verify(u => u.SalvarAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task LoginAsync_SemVinculoAtivo_ShouldThrowDomainExceptionSemAbrirSessao()
    {
        ConfigurarUsuarioComSenhaValida();

        await Assert.ThrowsAsync<DomainException>(() => CriarService().LoginAsync(new LoginCommand("fulano@action.com", "SenhaForte123")));

        _sessaoMock.Verify(s => s.EntrarAsync(It.IsAny<Usuario>(), It.IsAny<Parceiro?>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task LoginAsync_AdminDaPlataformaSemVinculo_ShouldEntrarSemOrganizacao()
    {
        var admin = ConfigurarUsuarioComSenhaValida(Usuario.CriarAdminPlataforma("Admin", "admin@action.com", "hash-salvo"));

        var resultado = await CriarService().LoginAsync(new LoginCommand("admin@action.com", "SenhaForte123"));

        Assert.Null(resultado.Usuario.Perfil);
        Assert.Null(resultado.Usuario.OrganizacaoId);
        Assert.True(resultado.EhAdminPlataforma);
        Assert.Empty(resultado.Organizacoes);
        _sessaoMock.Verify(s => s.EntrarAsync(admin, null, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task LoginAsync_WithWrongPassword_ShouldThrowDomainException()
    {
        var usuario = Usuario.Create("Admin", "admin@action.com", "hash-salvo");

        _usuarioRepositoryMock.Setup(r => r.GetByEmailAsync("admin@action.com", It.IsAny<CancellationToken>())).ReturnsAsync(usuario);
        _passwordHasherMock.Setup(p => p.Verify("errada", "hash-salvo")).Returns(false);

        await Assert.ThrowsAsync<DomainException>(() => CriarService().LoginAsync(new LoginCommand("admin@action.com", "errada")));
    }

    [Fact]
    public async Task LoginAsync_WithUnknownEmail_ShouldThrowDomainException()
    {
        _usuarioRepositoryMock.Setup(r => r.GetByEmailAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync((Usuario?)null);

        await Assert.ThrowsAsync<DomainException>(() => CriarService().LoginAsync(new LoginCommand("naoexiste@action.com", "qualquer")));
    }

    [Fact]
    public async Task CadastrarOrganizacaoAsync_ComDadosValidos_ShouldCriarOrganizacaoUsuarioMembroEAbrirSessao()
    {
        _passwordHasherMock.Setup(p => p.Hash("SenhaForte123")).Returns("hash");
        Parceiro? membroCriado = null;
        _parceiroRepositoryMock.Setup(r => r.AddAsync(It.IsAny<Parceiro>(), It.IsAny<CancellationToken>()))
            .Callback<Parceiro, CancellationToken>((p, _) => membroCriado = p);

        var resultado = await CriarService().CadastrarOrganizacaoAsync(ComandoCadastro());

        Assert.Equal("Administrador", resultado.Administrador.Perfil);
        Assert.Equal(resultado.Organizacao.Id, resultado.Administrador.OrganizacaoId);
        Assert.NotNull(membroCriado);
        Assert.Equal(resultado.Administrador.Id, membroCriado!.UsuarioId);
        Assert.Equal(FuncaoParceiro.Administrativo, membroCriado.Funcao);
        _unitOfWorkMock.Verify(u => u.SalvarAsync(It.IsAny<CancellationToken>()), Times.Once);
        _organizacaoRepositoryMock.Verify(r => r.AddAsync(It.IsAny<Organizacao>(), It.IsAny<CancellationToken>()), Times.Once);
        _usuarioRepositoryMock.Verify(r => r.AddAsync(It.IsAny<Usuario>(), It.IsAny<CancellationToken>()), Times.Once);
        _sessaoMock.Verify(s => s.EntrarAsync(It.IsAny<Usuario>(), membroCriado, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CadastrarOrganizacaoAsync_QuandoEmailJaCadastrado_ShouldThrowDomainExceptionSemPersistir()
    {
        _usuarioRepositoryMock.Setup(r => r.GetByEmailAsync("admin@action.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(Usuario.Create("Admin", "admin@action.com", "hash"));

        var excecao = await Assert.ThrowsAsync<CampoInvalidoException>(() => CriarService().CadastrarOrganizacaoAsync(ComandoCadastro()));

        Assert.Equal("EmailAdministrador", excecao.Campo);
        _organizacaoRepositoryMock.Verify(r => r.AddAsync(It.IsAny<Organizacao>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CadastrarOrganizacaoAsync_ComApenasOsDadosEssenciais_ShouldCriarOrganizacaoComPadroes()
    {
        _passwordHasherMock.Setup(p => p.Hash("SenhaForte123")).Returns("hash");
        Organizacao? criada = null;
        _organizacaoRepositoryMock.Setup(r => r.AddAsync(It.IsAny<Organizacao>(), It.IsAny<CancellationToken>()))
            .Callback<Organizacao, CancellationToken>((o, _) => criada = o);

        await CriarService().CadastrarOrganizacaoAsync(ComandoCadastro());

        Assert.NotNull(criada);
        Assert.Equal("Action", criada!.Nome);
        Assert.Equal("Action", criada.RazaoSocial);
        Assert.Equal("admin@action.com", criada.Email.Value);
        Assert.Equal(0m, criada.PercentualImposto);
        Assert.Null(criada.Cep);
        Assert.Null(criada.Telefone);
    }

    [Fact]
    public async Task CadastrarOrganizacaoAsync_ComDadosOpcionais_ShouldAplicarOsInformados()
    {
        _passwordHasherMock.Setup(p => p.Hash("SenhaForte123")).Returns("hash");
        Organizacao? criada = null;
        _organizacaoRepositoryMock.Setup(r => r.AddAsync(It.IsAny<Organizacao>(), It.IsAny<CancellationToken>()))
            .Callback<Organizacao, CancellationToken>((o, _) => criada = o);
        var comando = ComandoCadastro() with { Cep = "01000000", Telefone = "11987654321", PercentualImposto = 7.5m, RazaoSocial = "Action Ltda" };

        await CriarService().CadastrarOrganizacaoAsync(comando);

        Assert.Equal("Action Ltda", criada!.RazaoSocial);
        Assert.Equal("01.000-000", criada.Cep!.Value);
        Assert.Equal(7.5m, criada.PercentualImposto);
    }

    [Fact]
    public async Task CadastrarOrganizacaoAsync_QuandoCnpjJaCadastrado_ShouldThrowDomainExceptionSemPersistir()
    {
        _organizacaoRepositoryMock.Setup(r => r.ExisteComCnpjAsync("11444777000161", It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var excecaoCnpj = await Assert.ThrowsAsync<CampoInvalidoException>(() => CriarService().CadastrarOrganizacaoAsync(ComandoCadastro()));

        Assert.Equal("Cnpj", excecaoCnpj.Campo);
        _organizacaoRepositoryMock.Verify(r => r.AddAsync(It.IsAny<Organizacao>(), It.IsAny<CancellationToken>()), Times.Never);
        _usuarioRepositoryMock.Verify(r => r.AddAsync(It.IsAny<Usuario>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ObterSessaoAtualAsync_ShouldRefletirOrganizacaoAtivaDaSessaoEListarVinculos()
    {
        var organizacaoAtiva = Guid.NewGuid();
        var usuario = ConfigurarUsuarioDaSessao(organizacaoAtiva);
        var outro = Membro(usuario, PerfilUsuario.Administrador);
        var ativo = Parceiro.Create(organizacaoAtiva, usuario.Nome, null, TipoContratoParceiro.CltPj8Horas, FuncaoParceiro.Qa, 0m, PerfilUsuario.Colaborador, usuario.Id);
        ConfigurarVinculos(usuario, outro, ativo);

        var sessao = await CriarService().ObterSessaoAtualAsync();

        Assert.Equal(organizacaoAtiva, sessao.Usuario.OrganizacaoId);
        Assert.Equal("Colaborador", sessao.Usuario.Perfil);
        Assert.Equal(2, sessao.Organizacoes.Count);
    }

    [Fact]
    public async Task TrocarOrganizacaoAsync_ComVinculoAtivo_ShouldReemitirSessaoERegistrarUltimoAcesso()
    {
        var usuario = ConfigurarUsuarioDaSessao(Guid.NewGuid());
        var destino = Membro(usuario, PerfilUsuario.Gestor);
        ConfigurarVinculos(usuario, Membro(usuario, PerfilUsuario.Administrador), destino);

        var sessao = await CriarService().TrocarOrganizacaoAsync(new TrocarOrganizacaoCommand(destino.OrganizacaoId));

        Assert.Equal(destino.OrganizacaoId, sessao.Usuario.OrganizacaoId);
        Assert.Equal("Gestor", sessao.Usuario.Perfil);
        Assert.Equal(destino.OrganizacaoId, usuario.UltimaOrganizacaoId);
        _sessaoMock.Verify(s => s.EntrarAsync(usuario, destino, It.IsAny<CancellationToken>()), Times.Once);
        _unitOfWorkMock.Verify(u => u.SalvarAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task TrocarOrganizacaoAsync_SemVinculoNaOrganizacao_ShouldThrowDomainExceptionSemReemitirSessao()
    {
        var usuario = ConfigurarUsuarioDaSessao(Guid.NewGuid());
        ConfigurarVinculos(usuario, Membro(usuario, PerfilUsuario.Administrador));

        await Assert.ThrowsAsync<DomainException>(() => CriarService().TrocarOrganizacaoAsync(new TrocarOrganizacaoCommand(Guid.NewGuid())));

        _sessaoMock.Verify(s => s.EntrarAsync(It.IsAny<Usuario>(), It.IsAny<Parceiro?>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ValidarSessaoAsync_ComDadosIguaisAosDoBanco_ShouldRetornarTrue()
    {
        var usuario = ConfigurarUsuarioDaSessao();
        var membro = Membro(usuario, PerfilUsuario.Gestor);
        ConfigurarVinculos(usuario, membro);

        var valida = await CriarService().ValidarSessaoAsync(
            new ValidarSessaoQuery(usuario.Id, usuario.SecurityStamp, membro.OrganizacaoId, membro.Id, PerfilUsuario.Gestor));

        Assert.True(valida);
    }

    [Fact]
    public async Task ValidarSessaoAsync_ComSecurityStampRenovado_ShouldRetornarFalse()
    {
        var usuario = ConfigurarUsuarioDaSessao();
        var membro = Membro(usuario, PerfilUsuario.Gestor);
        ConfigurarVinculos(usuario, membro);
        var stampDaSessao = usuario.SecurityStamp;

        usuario.RenovarSecurityStamp();

        Assert.False(await CriarService().ValidarSessaoAsync(
            new ValidarSessaoQuery(usuario.Id, stampDaSessao, membro.OrganizacaoId, membro.Id, PerfilUsuario.Gestor)));
    }

    [Fact]
    public async Task ValidarSessaoAsync_QuandoPerfilDoVinculoMudou_ShouldRetornarFalse()
    {
        var usuario = ConfigurarUsuarioDaSessao();
        var membro = Membro(usuario, PerfilUsuario.Colaborador);
        ConfigurarVinculos(usuario, membro);

        Assert.False(await CriarService().ValidarSessaoAsync(
            new ValidarSessaoQuery(usuario.Id, usuario.SecurityStamp, membro.OrganizacaoId, membro.Id, PerfilUsuario.Administrador)));
    }

    [Fact]
    public async Task ValidarSessaoAsync_QuandoVinculoNaoEstaMaisAtivo_ShouldRetornarFalse()
    {
        var usuario = ConfigurarUsuarioDaSessao();

        Assert.False(await CriarService().ValidarSessaoAsync(
            new ValidarSessaoQuery(usuario.Id, usuario.SecurityStamp, Guid.NewGuid(), Guid.NewGuid(), PerfilUsuario.Colaborador)));
    }

    [Fact]
    public async Task ValidarSessaoAsync_SemOrganizacao_ShouldValerApenasParaAdminDaPlataforma()
    {
        var comum = ConfigurarUsuarioDaSessao();
        var admin = Usuario.CriarAdminPlataforma("Admin", "admin@action.com", "hash");
        _usuarioRepositoryMock.Setup(r => r.GetByIdAsync(admin.Id, It.IsAny<CancellationToken>())).ReturnsAsync(admin);

        Assert.False(await CriarService().ValidarSessaoAsync(new ValidarSessaoQuery(comum.Id, comum.SecurityStamp, null, null, null)));
        Assert.True(await CriarService().ValidarSessaoAsync(new ValidarSessaoQuery(admin.Id, admin.SecurityStamp, null, null, null, EhAdminPlataforma: true)));
    }

    [Fact]
    public async Task ValidarSessaoAsync_ComPapelDePlataformaSemAFlagNoBanco_ShouldRetornarFalse()
    {
        // Sessão aberta como admin da plataforma de alguém que perdeu esse acesso depois.
        var usuario = ConfigurarUsuarioDaSessao();
        var membro = Membro(usuario, PerfilUsuario.Colaborador);
        ConfigurarVinculos(usuario, membro);

        Assert.False(await CriarService().ValidarSessaoAsync(
            new ValidarSessaoQuery(usuario.Id, usuario.SecurityStamp, membro.OrganizacaoId, membro.Id, PerfilUsuario.Colaborador, EhAdminPlataforma: true)));
        Assert.True(await CriarService().ValidarSessaoAsync(
            new ValidarSessaoQuery(usuario.Id, usuario.SecurityStamp, membro.OrganizacaoId, membro.Id, PerfilUsuario.Colaborador)));
    }
}
