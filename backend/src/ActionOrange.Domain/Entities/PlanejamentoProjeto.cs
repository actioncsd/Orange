using ActionOrange.Domain.Exceptions;

namespace ActionOrange.Domain.Entities;

/// <summary>
/// Além de registrar o planejamento de horas/custo, esta é a tabela que concede acesso:
/// um Parceiro só pode apontar horas num Projeto se existir aqui um registro com <see cref="Ativo"/> = true.
/// Isso permite que um Parceiro atue em projetos de organizações diferentes da sua organização "dona" de cadastro.
/// </summary>
public class PlanejamentoProjeto
{
    public Guid Id { get; private set; }
    public Guid OrganizacaoId { get; private set; }
    public Guid ProjetoId { get; private set; }
    public Guid ParceiroId { get; private set; }
    public decimal? CustoHoraParceiro { get; private set; }
    public int QuantidadeHorasParceiro { get; private set; }
    public decimal CustoParceiroProjeto { get; private set; }
    public bool Ativo { get; private set; }

    private PlanejamentoProjeto() { }

    private PlanejamentoProjeto(
        Guid id, Guid organizacaoId, Guid projetoId, Guid parceiroId, decimal? custoHoraParceiro, int quantidadeHorasParceiro, bool ativo)
    {
        Id = id;
        OrganizacaoId = organizacaoId;
        ProjetoId = projetoId;
        ParceiroId = parceiroId;
        CustoHoraParceiro = custoHoraParceiro;
        QuantidadeHorasParceiro = quantidadeHorasParceiro;
        Ativo = ativo;
    }

    public static PlanejamentoProjeto Create(
        Guid organizacaoId, Guid projetoId, Guid parceiroId, int quantidadeHorasParceiro,
        decimal custoHoraCadastradoNoParceiro, decimal? custoHoraParceiroEspecifico = null)
    {
        if (organizacaoId == Guid.Empty)
            throw new DomainException("O planejamento deve estar vinculado a uma organização.");

        if (projetoId == Guid.Empty)
            throw new DomainException("O planejamento deve estar vinculado a um projeto.");

        if (parceiroId == Guid.Empty)
            throw new DomainException("O planejamento deve estar vinculado a um parceiro.");

        if (quantidadeHorasParceiro <= 0)
            throw new DomainException("Quantidade de horas liberadas deve ser maior que zero.");

        if (custoHoraParceiroEspecifico is < 0)
            throw new DomainException("Custo hora do parceiro para o projeto não pode ser negativo.");

        var planejamento = new PlanejamentoProjeto(
            Guid.NewGuid(), organizacaoId, projetoId, parceiroId, custoHoraParceiroEspecifico, quantidadeHorasParceiro, ativo: true);
        planejamento.RecalcularCusto(custoHoraCadastradoNoParceiro);

        return planejamento;
    }

    public static PlanejamentoProjeto Restore(
        Guid id, Guid organizacaoId, Guid projetoId, Guid parceiroId, decimal? custoHoraParceiro,
        int quantidadeHorasParceiro, decimal custoParceiroProjeto, bool ativo)
    {
        var planejamento = new PlanejamentoProjeto(id, organizacaoId, projetoId, parceiroId, custoHoraParceiro, quantidadeHorasParceiro, ativo);
        planejamento.CustoParceiroProjeto = custoParceiroProjeto;
        return planejamento;
    }

    public void Atualizar(int quantidadeHorasParceiro, decimal? custoHoraParceiroEspecifico, decimal custoHoraCadastradoNoParceiro)
    {
        if (quantidadeHorasParceiro <= 0)
            throw new DomainException("Quantidade de horas liberadas deve ser maior que zero.");

        if (custoHoraParceiroEspecifico is < 0)
            throw new DomainException("Custo hora do parceiro para o projeto não pode ser negativo.");

        QuantidadeHorasParceiro = quantidadeHorasParceiro;
        CustoHoraParceiro = custoHoraParceiroEspecifico;
        RecalcularCusto(custoHoraCadastradoNoParceiro);
    }

    public void RecalcularCusto(decimal custoHoraCadastradoNoParceiro)
    {
        var custoHoraEfetivo = CustoHoraParceiro is > 0 ? CustoHoraParceiro.Value : custoHoraCadastradoNoParceiro;
        CustoParceiroProjeto = custoHoraEfetivo * QuantidadeHorasParceiro;
    }

    public void Ativar() => Ativo = true;

    public void Inativar() => Ativo = false;
}
