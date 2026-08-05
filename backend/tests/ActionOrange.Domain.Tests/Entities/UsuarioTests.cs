using ActionOrange.Domain.Entities;
using ActionOrange.Domain.Enums;
using ActionOrange.Domain.Exceptions;
using Xunit;

namespace ActionOrange.Domain.Tests.Entities;

public class UsuarioTests
{
    [Fact]
    public void Create_AdministradorSemParceiro_ShouldSucceed()
    {
        var usuario = Usuario.Create(Guid.NewGuid(), null, "Admin Geral", "admin@action.com", "hash", PerfilUsuario.Administrador);

        Assert.Equal("admin@action.com", usuario.Email.Value);
        Assert.Null(usuario.ParceiroId);
    }

    [Fact]
    public void Create_ColaboradorSemParceiro_ShouldThrowDomainException()
    {
        Assert.Throws<DomainException>(() =>
            Usuario.Create(Guid.NewGuid(), null, "Consultor", "consultor@action.com", "hash", PerfilUsuario.Colaborador));
    }

    [Theory]
    [InlineData("email-invalido")]
    [InlineData("")]
    [InlineData("sem-arroba.com")]
    public void Create_WithInvalidEmail_ShouldThrowDomainException(string email)
    {
        Assert.Throws<DomainException>(() =>
            Usuario.Create(Guid.NewGuid(), null, "Admin", email, "hash", PerfilUsuario.Administrador));
    }

    [Fact]
    public void Create_ShouldNormalizeEmailToLowerCase()
    {
        var usuario = Usuario.Create(Guid.NewGuid(), null, "Admin", "ADMIN@Action.COM", "hash", PerfilUsuario.Administrador);

        Assert.Equal("admin@action.com", usuario.Email.Value);
    }

    [Fact]
    public void Inativar_ShouldSetAtivoToFalse()
    {
        var usuario = Usuario.Create(Guid.NewGuid(), null, "Admin", "admin@action.com", "hash", PerfilUsuario.Administrador);

        usuario.Inativar();

        Assert.False(usuario.Ativo);
    }

    [Fact]
    public void Update_ToColaboradorSemParceiro_ShouldThrowDomainException()
    {
        var usuario = Usuario.Create(Guid.NewGuid(), null, "Admin", "admin@action.com", "hash", PerfilUsuario.Administrador);

        Assert.Throws<DomainException>(() => usuario.Update(null, "Admin", PerfilUsuario.Colaborador));
    }

    [Fact]
    public void Update_WithValidData_ShouldChangeFields()
    {
        var usuario = Usuario.Create(Guid.NewGuid(), null, "Admin", "admin@action.com", "hash", PerfilUsuario.Administrador);

        usuario.Update(null, "Novo Nome", PerfilUsuario.Administrador);

        Assert.Equal("Novo Nome", usuario.Nome);
    }
}
