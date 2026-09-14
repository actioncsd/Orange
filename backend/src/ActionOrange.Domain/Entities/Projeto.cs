using ActionOrange.Domain.Abstractions;
using ActionOrange.Domain.Enums;
using ActionOrange.Domain.Exceptions;

namespace ActionOrange.Domain.Entities;

public class Projeto : ITenantEntity
{
    public Guid Id { get; private set; }
    public Guid OrganizacaoId { get; private set; }
    public Guid ContaId { get; private set; }
    public string CodigoProjeto { get; private set; } = string.Empty;
    public string Nome { get; private set; } = string.Empty;
    public string Descricao { get; private set; } = string.Empty;
    public Guid GerenteResponsavelId { get; private set; }
    public TipoProjeto TipoProjeto { get; private set; }
    public decimal CustoComercialPlanejado { get; private set; }
    public decimal ValorVenda { get; private set; }
    public decimal Impostos { get; private set; }
    public decimal MargemPlanejada { get; private set; }
    public bool Ativo { get; private set; }

    private Projeto() { }

    private Projeto(
        Guid id, Guid organizacaoId, Guid contaId, string codigoProjeto, string nome, string descricao,
        Guid gerenteResponsavelId, TipoProjeto tipoProjeto, decimal custoComercialPlanejado, decimal valorVenda, bool ativo)
    {
        Id = id;
        OrganizacaoId = organizacaoId;
        ContaId = contaId;
        CodigoProjeto = codigoProjeto;
        Nome = nome;
        Descricao = descricao;
        GerenteResponsavelId = gerenteResponsavelId;
        TipoProjeto = tipoProjeto;
        CustoComercialPlanejado = custoComercialPlanejado;
        ValorVenda = valorVenda;
        Ativo = ativo;
    }

    public static Projeto Create(
        Guid organizacaoId, Guid contaId, string codigoProjeto, string nome, string descricao, Guid gerenteResponsavelId,
        TipoProjeto tipoProjeto, decimal custoComercialPlanejado, decimal valorVenda, decimal percentualImpostoOrganizacao)
    {
        if (organizacaoId == Guid.Empty)
            throw new DomainException("O projeto deve estar vinculado a uma organização.");

        if (contaId == Guid.Empty)
            throw new DomainException("O projeto deve estar vinculado a uma conta.");

        if (gerenteResponsavelId == Guid.Empty)
            throw new DomainException("O projeto deve ter um gerente responsável.");

        var projeto = new Projeto(
            Guid.NewGuid(), organizacaoId, contaId, codigoProjeto, nome, descricao,
            gerenteResponsavelId, tipoProjeto, custoComercialPlanejado, valorVenda, ativo: true);

        projeto.RecalcularImpostosEMargem(percentualImpostoOrganizacao);

        return projeto;
    }

    public static Projeto Restore(
        Guid id, Guid organizacaoId, Guid contaId, string codigoProjeto, string nome, string descricao, Guid gerenteResponsavelId,
        TipoProjeto tipoProjeto, decimal custoComercialPlanejado, decimal valorVenda, decimal impostos, decimal margemPlanejada, bool ativo)
    {
        var projeto = new Projeto(id, organizacaoId, contaId, codigoProjeto, nome, descricao, gerenteResponsavelId, tipoProjeto, custoComercialPlanejado, valorVenda, ativo);
        projeto.Impostos = impostos;
        projeto.MargemPlanejada = margemPlanejada;
        return projeto;
    }

    public void Update(
        string codigoProjeto, string nome, string descricao, Guid gerenteResponsavelId,
        TipoProjeto tipoProjeto, decimal custoComercialPlanejado, decimal valorVenda, decimal percentualImpostoOrganizacao)
    {
        if (gerenteResponsavelId == Guid.Empty)
            throw new DomainException("O projeto deve ter um gerente responsável.");

        CodigoProjeto = codigoProjeto;
        Nome = nome;
        Descricao = descricao;
        GerenteResponsavelId = gerenteResponsavelId;
        TipoProjeto = tipoProjeto;
        CustoComercialPlanejado = custoComercialPlanejado;
        ValorVenda = valorVenda;

        RecalcularImpostosEMargem(percentualImpostoOrganizacao);
    }

    public void Ativar() => Ativo = true;

    public void Inativar() => Ativo = false;

    public void RecalcularImpostosEMargem(decimal percentualImpostoOrganizacao)
    {
        Impostos = ValorVenda * (percentualImpostoOrganizacao / 100m);
        MargemPlanejada = ValorVenda - CustoComercialPlanejado - Impostos;
    }
}
