using ActionOrange.Application.Commands;
using ActionOrange.Application.Ports.Outbound;
using ActionOrange.Application.Services;
using ActionOrange.Domain.Entities;
using ActionOrange.Domain.Enums;
using ActionOrange.Domain.Exceptions;
using Moq;
using Xunit;

namespace ActionOrange.Application.Tests.Services;

public class AuthServiceTests
{
    private readonly Mock<IUsuarioRepository> _usuarioRepositoryMock = new();
    private readonly Mock<IOrganizacaoRepository> _organizacaoRepositoryMock = new();
    private readonly Mock<IParceiroRepository> _parceiroRepositoryMock = new();
    private readonly Mock<IPasswordHasher> _passwordHasherMock = new();
    private readonly Mock<ITokenGenerator> _tokenGeneratorMock = new();
    private readonly Mock<IUnitOfWork> _unitOfWorkMock = new();

    public AuthServiceTests()
    {
        _tokenGeneratorMock
            .Setup(t => t.Generate(It.IsAny<Usuario>(), It.IsAny<Parceiro?>()))
            .Returns(new TokenGerado("jwt-token", DateTime.UtcNow.AddHours(1)));
        _parceiroRepositoryMock
            .Setup(r => r.ListarVinculosAtivosDoUsuarioAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
    }

    private AuthService CriarService() => new(
        _usuarioRepositoryMock.Object, _organizacaoRepositoryMock.Object, _parceiroRepositoryMock.Object,
        _passwordHasherMock.Object, _tokenGeneratorMock.Object, _unitOfWorkMock.Object, TestMapper.Create());

    private static CadastrarOrganizacaoCommand ComandoCadastro(string emailAdministrador = "admin@action.com", string senha = "SenhaForte123") => new(
        "11444777000161", "Action", "Action Ltda", "Rua X", "Centro", "Sao Paulo", "01000000", "SP", "a@a.com", "11987654321", 10m,
        "Admin", emailAdministrador, senha);

    private Usuario ConfigurarUsuarioComSenhaValida(Usuario? usuario = null)
    {
        usuario ??= Usuario.Create("Fulano", "fulano@action.com", "hash-salvo");
        _usuarioRepositoryMock.Setup(r => r.GetByEmailAsync(usuario.Email.Value, It.IsAny<CancellationToken>())).ReturnsAsync(usuario);
        _passwordHasherMock.Setup(p => p.Verify("SenhaForte123", "hash-salvo")).Returns(true);
        return usuario;
    }

    private void ConfigurarVinculos(Usuario usuario, params Parceiro[] vinculos)
        => _parceiroRepositoryMock
            .Setup(r => r.ListarVinculosAtivosDoUsuarioAsync(usuario.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(vinculos);

    private static Parceiro Membro(Usuario usuario, PerfilUsuario perfil) => Parceiro.Create(
        Guid.NewGuid(), usuario.Nome, cpf: null, TipoContratoParceiro.CltPj8Horas, FuncaoParceiro.Desenvolvedor, 0m, perfil, usuario.Id);

    [Fact]
    public async Task LoginAsync_ComVinculo_ShouldGerarSessaoNaOrganizacaoDoVinculo()
    {
        var usuario = ConfigurarUsuarioComSenhaValida();
        var membro = Membro(usuario, PerfilUsuario.Gestor);
        ConfigurarVinculos(usuario, membro);

        var resultado = await CriarService().LoginAsync(new LoginCommand("fulano@action.com", "SenhaForte123"));

        Assert.Equal("jwt-token", resultado.Token);
        Assert.Equal("Gestor", resultado.Usuario.Perfil);
        Assert.Equal(membro.OrganizacaoId, resultado.Usuario.OrganizacaoId);
        Assert.Equal(membro.Id, resultado.Usuario.ParceiroId);
        _tokenGeneratorMock.Verify(t => t.Generate(usuario, membro), Times.Once);
        Assert.Equal(membro.OrganizacaoId, usuario.UltimaOrganizacaoId);
    }

    [Fact]
    public async Task LoginAsync_ComVariosVinculos_ShouldPriorizarUltimaOrganizacaoAcessada()
    {
        var usuario = ConfigurarUsuarioComSenhaValida();
        var primeiro = Membro(usuario, PerfilUsuario.Administrador);
        var ultimoAcessado = Membro(usuario, PerfilUsuario.Colaborador);
        usuario.RegistrarAcesso(ultimoAcessado.OrganizacaoId);
        ConfigurarVinculos(usuario, primeiro, ultimoAcessado);

        var resultado = await CriarService().LoginAsync(new LoginCommand("fulano@action.com", "SenhaForte123"));

        Assert.Equal(ultimoAcessado.OrganizacaoId, resultado.Usuario.OrganizacaoId);
        Assert.Equal("Colaborador", resultado.Usuario.Perfil);
        _unitOfWorkMock.Verify(u => u.SalvarAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task LoginAsync_SemVinculoAtivo_ShouldThrowDomainException()
    {
        ConfigurarUsuarioComSenhaValida();

        await Assert.ThrowsAsync<DomainException>(() => CriarService().LoginAsync(new LoginCommand("fulano@action.com", "SenhaForte123")));
    }

    [Fact]
    public async Task LoginAsync_AdminDaPlataformaSemVinculo_ShouldEntrarSemOrganizacao()
    {
        var admin = ConfigurarUsuarioComSenhaValida(Usuario.CriarAdminPlataforma("Admin", "admin@action.com", "hash-salvo"));

        var resultado = await CriarService().LoginAsync(new LoginCommand("admin@action.com", "SenhaForte123"));

        Assert.Equal("AdminGeral", resultado.Usuario.Perfil);
        Assert.Null(resultado.Usuario.OrganizacaoId);
        _tokenGeneratorMock.Verify(t => t.Generate(admin, null), Times.Once);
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
    public async Task CadastrarOrganizacaoAsync_ComDadosValidos_ShouldCriarOrganizacaoUsuarioEMembroAdministrador()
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
    }

    [Fact]
    public async Task CadastrarOrganizacaoAsync_QuandoEmailJaCadastrado_ShouldThrowDomainExceptionSemPersistir()
    {
        _usuarioRepositoryMock.Setup(r => r.GetByEmailAsync("admin@action.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(Usuario.Create("Admin", "admin@action.com", "hash"));

        await Assert.ThrowsAsync<DomainException>(() => CriarService().CadastrarOrganizacaoAsync(ComandoCadastro()));

        _organizacaoRepositoryMock.Verify(r => r.AddAsync(It.IsAny<Organizacao>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CadastrarOrganizacaoAsync_QuandoCnpjJaCadastrado_ShouldThrowDomainExceptionSemPersistir()
    {
        _organizacaoRepositoryMock.Setup(r => r.ExisteComCnpjAsync("11444777000161", It.IsAny<CancellationToken>())).ReturnsAsync(true);

        await Assert.ThrowsAsync<DomainException>(() => CriarService().CadastrarOrganizacaoAsync(ComandoCadastro()));

        _organizacaoRepositoryMock.Verify(r => r.AddAsync(It.IsAny<Organizacao>(), It.IsAny<CancellationToken>()), Times.Never);
        _usuarioRepositoryMock.Verify(r => r.AddAsync(It.IsAny<Usuario>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
