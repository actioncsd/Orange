using ActionOrange.Domain.Entities;
using ActionOrange.Domain.Exceptions;
using Xunit;

namespace ActionOrange.Domain.Tests.Entities;

public class ContaTests
{
    private static Conta CriarConta() => Conta.Create(
        Guid.NewGuid(), "11444777000161", "Cliente X", "Cliente X Ltda", "Rua A", "Centro", "Sao Paulo", "01000000", "SP", "a@a.com", "11987654321");

    [Fact]
    public void Create_ShouldStartAtivo()
    {
        var conta = CriarConta();

        Assert.True(conta.Ativo);
    }

    [Fact]
    public void Inativar_ShouldSetAtivoToFalse()
    {
        var conta = CriarConta();

        conta.Inativar();

        Assert.False(conta.Ativo);
    }

    [Fact]
    public void Ativar_AfterInativar_ShouldSetAtivoToTrue()
    {
        var conta = CriarConta();
        conta.Inativar();

        conta.Ativar();

        Assert.True(conta.Ativo);
    }

    [Fact]
    public void Update_WithValidData_ShouldChangeFields()
    {
        var conta = CriarConta();

        conta.Update("Novo Nome", "Nova Razão Social", "Rua B", "Bairro B", "Rio de Janeiro", "02000000", "RJ", "novo@a.com", "21987654321");

        Assert.Equal("Novo Nome", conta.Nome);
        Assert.Equal("RJ", conta.Uf);
    }

    [Fact]
    public void Update_WithEmptyNome_ShouldThrowDomainException()
    {
        var conta = CriarConta();

        Assert.Throws<DomainException>(() =>
            conta.Update("", "Nova Razão Social", "Rua B", "Bairro B", "Rio de Janeiro", "02000000", "RJ", "novo@a.com", "21987654321"));
    }
}
