using ActionOrange.Domain.Entities;
using ActionOrange.Domain.Exceptions;
using Xunit;

namespace ActionOrange.Domain.Tests.Entities;

public class UsuarioTests
{
    [Fact]
    public void Create_ShouldCriarIdentidadeGlobalAtivaSemOrganizacao()
    {
        var usuario = Usuario.Create("Fulano", "fulano@action.com", "hash");

        Assert.Equal("fulano@action.com", usuario.Email.Value);
        Assert.True(usuario.Ativo);
        Assert.False(usuario.EhAdminPlataforma);
        Assert.Null(usuario.UltimaOrganizacaoId);
        Assert.Null(usuario.Cpf);
        Assert.NotEqual(Guid.Empty, usuario.SecurityStamp);
    }

    [Theory]
    [InlineData("email-invalido")]
    [InlineData("")]
    [InlineData("sem-arroba.com")]
    public void Create_WithInvalidEmail_ShouldThrowDomainException(string email)
    {
        Assert.Throws<DomainException>(() => Usuario.Create("Admin", email, "hash"));
    }

    [Fact]
    public void Create_ShouldNormalizeEmailToLowerCase()
    {
        var usuario = Usuario.Create("Admin", "ADMIN@Action.COM", "hash");

        Assert.Equal("admin@action.com", usuario.Email.Value);
    }

    [Fact]
    public void Create_ComCpf_ShouldFormatarCpf()
    {
        var usuario = Usuario.Create("Fulano", "fulano@action.com", "hash", "11144477735");

        Assert.Equal("111.444.777-35", usuario.Cpf!.Value);
    }

    [Fact]
    public void CriarAdminPlataforma_ShouldMarcarComoAdminDaPlataforma()
    {
        var usuario = Usuario.CriarAdminPlataforma("Admin", "admin@action.com", "hash");

        Assert.True(usuario.EhAdminPlataforma);
    }

    [Fact]
    public void DefinirCpf_QuandoJaPossuiOutroCpf_ShouldThrowDomainException()
    {
        var usuario = Usuario.Create("Fulano", "fulano@action.com", "hash", "111.444.777-35");

        Assert.Throws<DomainException>(() => usuario.DefinirCpf("529.982.247-25"));
    }

    [Fact]
    public void RegistrarAcesso_ShouldGuardarUltimaOrganizacao()
    {
        var usuario = Usuario.Create("Fulano", "fulano@action.com", "hash");
        var organizacaoId = Guid.NewGuid();

        usuario.RegistrarAcesso(organizacaoId);

        Assert.Equal(organizacaoId, usuario.UltimaOrganizacaoId);
    }

    [Fact]
    public void Inativar_ShouldDesativarERenovarSecurityStamp()
    {
        var usuario = Usuario.Create("Admin", "admin@action.com", "hash");
        var stampAnterior = usuario.SecurityStamp;

        usuario.Inativar();

        Assert.False(usuario.Ativo);
        Assert.NotEqual(stampAnterior, usuario.SecurityStamp);
    }

    [Fact]
    public void AtualizarNome_WithValidData_ShouldChangeNome()
    {
        var usuario = Usuario.Create("Admin", "admin@action.com", "hash");

        usuario.AtualizarNome("Novo Nome");

        Assert.Equal("Novo Nome", usuario.Nome);
    }
}
