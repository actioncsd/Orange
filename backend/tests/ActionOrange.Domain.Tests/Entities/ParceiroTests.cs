using ActionOrange.Domain.Entities;
using ActionOrange.Domain.Enums;
using ActionOrange.Domain.Exceptions;
using Xunit;

namespace ActionOrange.Domain.Tests.Entities;

public class ParceiroTests
{
    private static Parceiro CriarParceiro() => Parceiro.Create(
        Guid.NewGuid(), "Fulano", "111.444.777-35", TipoContratoParceiro.CltPj8Horas, FuncaoParceiro.Desenvolvedor, 50m);

    [Fact]
    public void Create_ShouldStartAtivo()
    {
        var parceiro = CriarParceiro();

        Assert.True(parceiro.Ativo);
    }

    [Fact]
    public void Inativar_ShouldSetAtivoToFalse()
    {
        var parceiro = CriarParceiro();

        parceiro.Inativar();

        Assert.False(parceiro.Ativo);
    }

    [Fact]
    public void Update_WithValidData_ShouldChangeFields()
    {
        var parceiro = CriarParceiro();

        parceiro.Update("Novo Nome", TipoContratoParceiro.Estagiario6Horas, FuncaoParceiro.Qa, 30m);

        Assert.Equal("Novo Nome", parceiro.Nome);
        Assert.Equal(FuncaoParceiro.Qa, parceiro.Funcao);
        Assert.Equal(30m, parceiro.CustoHora);
    }

    [Fact]
    public void Update_WithNegativeCustoHora_ShouldThrowDomainException()
    {
        var parceiro = CriarParceiro();

        Assert.Throws<DomainException>(() => parceiro.Update("Nome", TipoContratoParceiro.CltPj8Horas, FuncaoParceiro.Qa, -1m));
    }
}
