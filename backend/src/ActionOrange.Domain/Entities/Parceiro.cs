using ActionOrange.Domain.Enums;
using ActionOrange.Domain.Exceptions;
using ActionOrange.Domain.ValueObjects;

namespace ActionOrange.Domain.Entities;

public class Parceiro
{
    public Guid Id { get; private set; }
    public Guid OrganizacaoId { get; private set; }
    public string Nome { get; private set; } = string.Empty;
    public Cpf Cpf { get; private set; } = null!;
    public TipoContratoParceiro TipoContrato { get; private set; }
    public FuncaoParceiro Funcao { get; private set; }
    public decimal CustoHora { get; private set; }
    public bool Ativo { get; private set; }

    private Parceiro() { }

    private Parceiro(
        Guid id, Guid organizacaoId, string nome, Cpf cpf,
        TipoContratoParceiro tipoContrato, FuncaoParceiro funcao, decimal custoHora, bool ativo)
    {
        Id = id;
        OrganizacaoId = organizacaoId;
        Nome = nome;
        Cpf = cpf;
        TipoContrato = tipoContrato;
        Funcao = funcao;
        CustoHora = custoHora;
        Ativo = ativo;
    }

    public static Parceiro Create(
        Guid organizacaoId, string nome, string cpf,
        TipoContratoParceiro tipoContrato, FuncaoParceiro funcao, decimal custoHora)
    {
        if (organizacaoId == Guid.Empty)
            throw new DomainException("O parceiro deve estar vinculado a uma organização.");

        ValidarCampos(nome, custoHora);

        return new Parceiro(Guid.NewGuid(), organizacaoId, nome, Cpf.Create(cpf), tipoContrato, funcao, custoHora, ativo: true);
    }

    public static Parceiro Restore(
        Guid id, Guid organizacaoId, string nome, Cpf cpf,
        TipoContratoParceiro tipoContrato, FuncaoParceiro funcao, decimal custoHora, bool ativo)
        => new(id, organizacaoId, nome, cpf, tipoContrato, funcao, custoHora, ativo);

    public void Update(string nome, TipoContratoParceiro tipoContrato, FuncaoParceiro funcao, decimal custoHora)
    {
        ValidarCampos(nome, custoHora);

        Nome = nome;
        TipoContrato = tipoContrato;
        Funcao = funcao;
        CustoHora = custoHora;
    }

    public void Ativar() => Ativo = true;

    public void Inativar() => Ativo = false;

    public bool EhAdministrativo => Funcao == FuncaoParceiro.Administrativo;

    public bool EhGerente => Funcao == FuncaoParceiro.GerenteDeProjetos;

    private static void ValidarCampos(string nome, decimal custoHora)
    {
        if (string.IsNullOrWhiteSpace(nome))
            throw new DomainException("Nome do parceiro não pode ser vazio.");

        if (nome.Length > 40)
            throw new DomainException("Nome do parceiro não pode exceder 40 posições.");

        if (custoHora < 0)
            throw new DomainException("Custo hora do parceiro não pode ser negativo.");
    }
}
