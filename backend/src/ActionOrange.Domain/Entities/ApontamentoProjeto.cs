using ActionOrange.Domain.Exceptions;

namespace ActionOrange.Domain.Entities;

public class ApontamentoProjeto
{
    public Guid Id { get; private set; }
    public Guid OrganizacaoId { get; private set; }
    public Guid ParceiroId { get; private set; }
    public DateOnly DataApontamento { get; private set; }
    public Guid ProjetoId { get; private set; }
    public string DescricaoAtividade { get; private set; } = string.Empty;
    public decimal HorasAlocadas { get; private set; }

    private ApontamentoProjeto() { }

    private ApontamentoProjeto(
        Guid id, Guid organizacaoId, Guid parceiroId, DateOnly dataApontamento, Guid projetoId, string descricaoAtividade, decimal horasAlocadas)
    {
        Id = id;
        OrganizacaoId = organizacaoId;
        ParceiroId = parceiroId;
        DataApontamento = dataApontamento;
        ProjetoId = projetoId;
        DescricaoAtividade = descricaoAtividade;
        HorasAlocadas = horasAlocadas;
    }

    public static ApontamentoProjeto Create(
        Guid organizacaoId, Guid parceiroId, DateOnly dataApontamento, Guid projetoId, string descricaoAtividade, decimal horasAlocadas, DateOnly hoje)
    {
        if (organizacaoId == Guid.Empty)
            throw new DomainException("O apontamento deve estar vinculado a uma organização.");

        if (parceiroId == Guid.Empty)
            throw new DomainException("O apontamento deve estar vinculado a um parceiro.");

        if (projetoId == Guid.Empty)
            throw new DomainException("O apontamento deve estar vinculado a um projeto.");

        if (dataApontamento > hoje)
            throw new DomainException("Não é permitido apontar horas em datas futuras.");

        if (string.IsNullOrWhiteSpace(descricaoAtividade) || descricaoAtividade.Length > 50)
            throw new DomainException("Descrição da atividade é obrigatória e não pode exceder 50 posições.");

        if (horasAlocadas <= 0)
            throw new DomainException("Horas alocadas devem ser maiores que zero.");

        return new ApontamentoProjeto(Guid.NewGuid(), organizacaoId, parceiroId, dataApontamento, projetoId, descricaoAtividade, horasAlocadas);
    }

    public static ApontamentoProjeto Restore(
        Guid id, Guid organizacaoId, Guid parceiroId, DateOnly dataApontamento, Guid projetoId, string descricaoAtividade, decimal horasAlocadas)
        => new(id, organizacaoId, parceiroId, dataApontamento, projetoId, descricaoAtividade, horasAlocadas);
}
