using ActionOrange.Domain.Exceptions;
using ActionOrange.Domain.ValueObjects;
using Xunit;

namespace ActionOrange.Domain.Tests.ValueObjects;

public class EmailTests
{
    [Fact]
    public void Create_WithValidEmail_ShouldNormalizeToLowerCase()
    {
        var email = Email.Create("Usuario.Teste@Action.COM");

        Assert.Equal("usuario.teste@action.com", email.Value);
    }

    [Theory]
    [InlineData("")]
    [InlineData("sem-arroba.com")]
    [InlineData("sem-dominio@")]
    [InlineData("com-espaco @dominio.com")]
    [InlineData("dominio-sem-tld@dominio")]
    [InlineData("tld-muito-curto@dominio.c")]
    [InlineData("@dominio.com")]
    [InlineData("usuario@.com")]
    public void Create_WithInvalidFormat_ShouldThrowDomainException(string email)
    {
        Assert.Throws<DomainException>(() => Email.Create(email));
    }

    [Fact]
    public void Create_ExceedingMaxLength_ShouldThrowDomainException()
    {
        var localPart = new string('a', 250);

        Assert.Throws<DomainException>(() => Email.Create($"{localPart}@dominio.com"));
    }
}
