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

public class AuthServiceTests
{
    private readonly Mock<IUsuarioRepository> _usuarioRepositoryMock = new();
    private readonly Mock<IOrganizacaoRepository> _organizacaoRepositoryMock = new();
    private readonly Mock<IPasswordHasher> _passwordHasherMock = new();
    private readonly Mock<ITokenGenerator> _tokenGeneratorMock = new();
    private readonly Mock<IUnitOfWork> _unitOfWorkMock = new();

    public AuthServiceTests()
    {
        _unitOfWorkMock
            .Setup(u => u.ExecutarEmTransacaoAsync(It.IsAny<Func<Task<bool>>>(), It.IsAny<CancellationToken>()))
            .Returns((Func<Task<bool>> operacao, CancellationToken _) => operacao());
    }

    private AuthService CriarService() => new(
        _usuarioRepositoryMock.Object, _organizacaoRepositoryMock.Object, _passwordHasherMock.Object,
        _tokenGeneratorMock.Object, _unitOfWorkMock.Object, TestMapper.Create());

    private static CadastrarOrganizacaoCommand ComandoCadastro(string emailAdministrador = "admin@action.com", string senha = "SenhaForte123") => new(
        "11444777000161", "Action", "Action Ltda", "Rua X", "Centro", "Sao Paulo", "01000000", "SP", "a@a.com", "11987654321", 10m,
        "Admin", emailAdministrador, senha);

    [Fact]
    public async Task LoginAsync_WithValidCredentials_ShouldReturnToken()
    {
        var usuario = Usuario.Create(Guid.NewGuid(), null, "Admin", "admin@action.com", "hash-salvo", PerfilUsuario.Administrador);

        _usuarioRepositoryMock.Setup(r => r.GetByEmailAsync("admin@action.com", It.IsAny<CancellationToken>())).ReturnsAsync(usuario);
        _passwordHasherMock.Setup(p => p.Verify("SenhaForte123", "hash-salvo")).Returns(true);
        _tokenGeneratorMock.Setup(t => t.Generate(usuario)).Returns(new TokenGerado("jwt-token", DateTime.UtcNow.AddHours(1)));

        var resultado = await CriarService().LoginAsync(new LoginCommand("admin@action.com", "SenhaForte123"));

        Assert.Equal("jwt-token", resultado.Token);
        Assert.Equal("admin@action.com", resultado.Usuario.Email);
    }

    [Fact]
    public async Task LoginAsync_WithWrongPassword_ShouldThrowDomainException()
    {
        var usuario = Usuario.Create(Guid.NewGuid(), null, "Admin", "admin@action.com", "hash-salvo", PerfilUsuario.Administrador);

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
    public async Task CadastrarOrganizacaoAsync_ComDadosValidos_ShouldCriarOrganizacaoEAdministradorNaMesmaTransacao()
    {
        _passwordHasherMock.Setup(p => p.Hash("SenhaForte123")).Returns("hash");

        var resultado = await CriarService().CadastrarOrganizacaoAsync(ComandoCadastro());

        Assert.Equal("Administrador", resultado.Administrador.Perfil);
        Assert.Equal(resultado.Organizacao.Id, resultado.Administrador.OrganizacaoId);
        _unitOfWorkMock.Verify(u => u.ExecutarEmTransacaoAsync(It.IsAny<Func<Task<bool>>>(), It.IsAny<CancellationToken>()), Times.Once);
        _organizacaoRepositoryMock.Verify(r => r.AddAsync(It.IsAny<Organizacao>(), It.IsAny<CancellationToken>()), Times.Once);
        _usuarioRepositoryMock.Verify(r => r.AddAsync(It.IsAny<Usuario>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CadastrarOrganizacaoAsync_QuandoEmailJaCadastrado_ShouldThrowDomainExceptionSemPersistir()
    {
        _usuarioRepositoryMock.Setup(r => r.GetByEmailAsync("admin@action.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(Usuario.Create(Guid.NewGuid(), null, "Admin", "admin@action.com", "hash", PerfilUsuario.Administrador));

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
