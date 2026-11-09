using System.Text.RegularExpressions;
using ActionOrange.Domain.Abstractions;
using ActionOrange.Domain.Exceptions;

namespace ActionOrange.Domain.Entities;

public class Projeto : ITenantEntity
{
    public const int TamanhoMaximoCodigoProposta = 30;

    public Guid Id { get; private set; }
    public Guid OrganizacaoId { get; private set; }
    public Guid ContaId { get; private set; }
    public string CodigoProjeto { get; private set; } = string.Empty;
    public string Nome { get; private set; } = string.Empty;
    public string Descricao { get; private set; } = string.Empty;
    public Guid GerenteResponsavelId { get; private set; }
    public Guid TipoDeProjetoId { get; private set; }
    public string? CodigoProposta { get; private set; }
    public decimal? CustoComercialPlanejado { get; private set; }
    public decimal? ValorVenda { get; private set; }
    public decimal? Impostos { get; private set; }
    public decimal? MargemPlanejada { get; private set; }
    public bool Ativo { get; private set; }

    private Projeto() { }

    private Projeto(
        Guid id, Guid organizacaoId, Guid contaId, string codigoProjeto, string nome, string descricao,
        Guid gerenteResponsavelId, Guid tipoDeProjetoId, string? codigoProposta, bool ativo)
    {
        Id = id;
        OrganizacaoId = organizacaoId;
        ContaId = contaId;
        CodigoProjeto = codigoProjeto;
        Nome = nome;
        Descricao = descricao;
        GerenteResponsavelId = gerenteResponsavelId;
        TipoDeProjetoId = tipoDeProjetoId;
        CodigoProposta = codigoProposta;
        Ativo = ativo;
    }

    public static Projeto Create(
        Guid organizacaoId, Guid contaId, string codigoProjeto, string nome, string descricao, Guid gerenteResponsavelId,
        Guid tipoDeProjetoId, string? codigoProposta, bool controlaCustoEVenda, decimal? custoComercialPlanejado,
        decimal? valorVenda, decimal percentualImpostoOrganizacao)
    {
        if (organizacaoId == Guid.Empty)
            throw new DomainException("O projeto deve estar vinculado a uma organização.");

        if (contaId == Guid.Empty)
            throw new DomainException("O projeto deve estar vinculado a uma conta.");

        if (gerenteResponsavelId == Guid.Empty)
            throw new DomainException("O projeto deve ter um gerente responsável.");

        if (tipoDeProjetoId == Guid.Empty)
            throw new CampoInvalidoException("TipoDeProjetoId", "Tipo de projeto é obrigatório.");

        var projeto = new Projeto(
            Guid.NewGuid(), organizacaoId, contaId, CodigoValido(codigoProjeto), nome, descricao,
            gerenteResponsavelId, tipoDeProjetoId, CodigoPropostaValido(codigoProposta), ativo: true);

        projeto.AplicarValores(controlaCustoEVenda, custoComercialPlanejado, valorVenda, percentualImpostoOrganizacao);

        return projeto;
    }

    public static Projeto Restore(
        Guid id, Guid organizacaoId, Guid contaId, string codigoProjeto, string nome, string descricao, Guid gerenteResponsavelId,
        Guid tipoDeProjetoId, string? codigoProposta, decimal? custoComercialPlanejado, decimal? valorVenda, decimal? impostos,
        decimal? margemPlanejada, bool ativo)
    {
        var projeto = new Projeto(id, organizacaoId, contaId, codigoProjeto, nome, descricao, gerenteResponsavelId, tipoDeProjetoId, codigoProposta, ativo)
        {
            CustoComercialPlanejado = custoComercialPlanejado,
            ValorVenda = valorVenda,
            Impostos = impostos,
            MargemPlanejada = margemPlanejada,
        };
        return projeto;
    }

    public void Update(
        string codigoProjeto, string nome, string descricao, Guid gerenteResponsavelId, Guid tipoDeProjetoId,
        string? codigoProposta, bool controlaCustoEVenda, decimal? custoComercialPlanejado, decimal? valorVenda,
        decimal percentualImpostoOrganizacao)
    {
        if (gerenteResponsavelId == Guid.Empty)
            throw new DomainException("O projeto deve ter um gerente responsável.");

        if (tipoDeProjetoId == Guid.Empty)
            throw new CampoInvalidoException("TipoDeProjetoId", "Tipo de projeto é obrigatório.");

        CodigoProjeto = CodigoValido(codigoProjeto);
        Nome = nome;
        Descricao = descricao;
        GerenteResponsavelId = gerenteResponsavelId;
        TipoDeProjetoId = tipoDeProjetoId;
        CodigoProposta = CodigoPropostaValido(codigoProposta);

        AplicarValores(controlaCustoEVenda, custoComercialPlanejado, valorVenda, percentualImpostoOrganizacao);
    }

    public void Ativar() => Ativo = true;

    public void Inativar() => Ativo = false;

    public void RecalcularImpostosEMargem(decimal percentualImpostoOrganizacao)
    {
        if (CustoComercialPlanejado is null || ValorVenda is null)
            return;

        Impostos = ValorVenda.Value * (percentualImpostoOrganizacao / 100m);
        MargemPlanejada = ValorVenda.Value - CustoComercialPlanejado.Value - Impostos.Value;
    }

    private void AplicarValores(bool controlaCustoEVenda, decimal? custo, decimal? venda, decimal percentualImpostoOrganizacao)
    {
        if (!controlaCustoEVenda)
            return;

        if (custo is null or < 0)
            throw new CampoInvalidoException("CustoComercialPlanejado", "Custo comercial planejado é obrigatório e não pode ser negativo.");

        if (venda is null or < 0)
            throw new CampoInvalidoException("ValorVenda", "Valor de venda é obrigatório e não pode ser negativo.");

        CustoComercialPlanejado = custo;
        ValorVenda = venda;
        RecalcularImpostosEMargem(percentualImpostoOrganizacao);
    }

    private static string CodigoValido(string codigo)
    {
        var valor = (codigo ?? string.Empty).Trim();

        if (!Regex.IsMatch(valor, "^[A-Za-z0-9-]{1,20}$"))
            throw new CampoInvalidoException("CodigoProjeto", "Código deve ter até 20 caracteres, apenas letras, números e hífen.");

        return valor;
    }

    private static string? CodigoPropostaValido(string? codigo)
    {
        if (string.IsNullOrWhiteSpace(codigo))
            return null;

        var valor = codigo.Trim();

        if (valor.Length > TamanhoMaximoCodigoProposta)
            throw new CampoInvalidoException("CodigoProposta", $"Código da proposta deve ter no máximo {TamanhoMaximoCodigoProposta} caracteres.");

        return valor;
    }
}
