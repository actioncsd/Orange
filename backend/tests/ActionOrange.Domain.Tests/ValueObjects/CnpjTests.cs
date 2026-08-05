using ActionOrange.Domain.Exceptions;
using ActionOrange.Domain.ValueObjects;
using Xunit;

namespace ActionOrange.Domain.Tests.ValueObjects;

public class CnpjTests
{
    [Fact]
    public void Create_WithValidNumericDigits_ShouldFormatWithMask()
    {
        var cnpj = Cnpj.Create("11444777000161");

        Assert.Equal("11.444.777/0001-61", cnpj.Value);
    }

    [Fact]
    public void Create_WithValidAlphanumericCharacters_ShouldFormatWithMask()
    {
        // Novo formato alfanumérico da Receita Federal: base de 12 caracteres + 2 dígitos verificadores.
        var cnpj = Cnpj.Create("A1B2C3D4E5F668");

        Assert.Equal("A1.B2C.3D4/E5F6-68", cnpj.Value);
    }

    [Fact]
    public void Create_WithLowerCaseAlphanumericCharacters_ShouldNormalizeToUpperCase()
    {
        var cnpj = Cnpj.Create("a1b2c3d4e5f668");

        Assert.Equal("A1.B2C.3D4/E5F6-68", cnpj.Value);
    }

    [Fact]
    public void Create_WithWrongCheckDigits_ShouldThrowDomainException()
    {
        Assert.Throws<DomainException>(() => Cnpj.Create("11444777000199"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("123")]
    [InlineData("123456789012345")]
    public void Create_WithInvalidLength_ShouldThrowDomainException(string value)
    {
        Assert.Throws<DomainException>(() => Cnpj.Create(value));
    }

    [Theory]
    [InlineData("00000000000000")]
    [InlineData("11111111111111")]
    [InlineData("99999999999999")]
    public void Create_WithAllCharactersEqual_ShouldThrowDomainException(string value)
    {
        // Sequências repetidas passam no cálculo dos dígitos verificadores e precisam ser barradas.
        Assert.Throws<DomainException>(() => Cnpj.Create(value));
    }
}
