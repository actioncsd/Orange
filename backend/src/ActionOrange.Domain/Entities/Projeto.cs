using ActionOrange.Domain.Enums;
using ActionOrange.Domain.Exceptions;

namespace ActionOrange.Domain.Entities;

public class Projeto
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

        ValidarCampos(codigoProjeto, nome, descricao, custoComercialPlanejado, valorVenda);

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

        ValidarCampos(codigoProjeto, nome, descricao, custoComercialPlanejado, valorVenda);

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

    private static void ValidarCampos(string codigoProjeto, string nome, string descricao, decimal custoComercialPlanejado, decimal valorVenda)
    {
        if (string.IsNullOrWhiteSpace(codigoProjeto))
            throw new DomainException("Código do projeto não pode ser vazio.");

        if (string.IsNullOrWhiteSpace(nome) || nome.Length > 40)
            throw new DomainException("Nome do projeto é obrigatório e não pode exceder 40 posições.");

        if (descricao.Length > 100)
            throw new DomainException("Descrição não pode exceder 100 posições.");

        if (custoComercialPlanejado < 0 || valorVenda < 0)
            throw new DomainException("Custo comercial planejado e valor de venda não podem ser negativos.");
    }
}
