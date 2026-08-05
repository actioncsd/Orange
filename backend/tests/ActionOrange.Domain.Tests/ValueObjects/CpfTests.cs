using ActionOrange.Domain.Exceptions;
using ActionOrange.Domain.ValueObjects;
using Xunit;

namespace ActionOrange.Domain.Tests.ValueObjects;

public class CpfTests
{
    [Fact]
    public void Create_WithValidDigits_ShouldFormatWithMask()
    {
        var cpf = Cpf.Create("11144477735");

        Assert.Equal("111.444.777-35", cpf.Value);
    }

    [Fact]
    public void Create_WithWrongCheckDigits_ShouldThrowDomainException()
    {
        Assert.Throws<DomainException>(() => Cpf.Create("11144477700"));
    }

    [Theory]
    [InlineData("00000000000")]
    [InlineData("11111111111")]
    [InlineData("99999999999")]
    public void Create_WithAllDigitsEqual_ShouldThrowDomainException(string value)
    {
        Assert.Throws<DomainException>(() => Cpf.Create(value));
    }

    [Theory]
    [InlineData("")]
    [InlineData("123")]
    [InlineData("123456789012")]
    public void Create_WithInvalidLength_ShouldThrowDomainException(string value)
    {
        Assert.Throws<DomainException>(() => Cpf.Create(value));
    }
}
