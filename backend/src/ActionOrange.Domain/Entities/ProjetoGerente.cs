using ActionOrange.Domain.Abstractions;
using ActionOrange.Domain.Exceptions;

namespace ActionOrange.Domain.Entities;

public class ProjetoGerente : ITenantEntity
{
    public Guid Id { get; private set; }
    public Guid OrganizacaoId { get; private set; }
    public Guid ProjetoId { get; private set; }
    public Guid TipoGerenteId { get; private set; }
    public Guid ParceiroId { get; private set; }

    private ProjetoGerente() { }

    private ProjetoGerente(Guid id, Guid organizacaoId, Guid projetoId, Guid tipoGerenteId, Guid parceiroId)
    {
        Id = id;
        OrganizacaoId = organizacaoId;
        ProjetoId = projetoId;
        TipoGerenteId = tipoGerenteId;
        ParceiroId = parceiroId;
    }

    public static ProjetoGerente Create(Guid organizacaoId, Guid projetoId, Guid tipoGerenteId, Guid parceiroId)
    {
        if (organizacaoId == Guid.Empty || projetoId == Guid.Empty || tipoGerenteId == Guid.Empty || parceiroId == Guid.Empty)
            throw new DomainException("Gerente do projeto inválido.");

        return new ProjetoGerente(Guid.NewGuid(), organizacaoId, projetoId, tipoGerenteId, parceiroId);
    }

    public static ProjetoGerente Restore(Guid id, Guid organizacaoId, Guid projetoId, Guid tipoGerenteId, Guid parceiroId)
        => new(id, organizacaoId, projetoId, tipoGerenteId, parceiroId);

    public void TrocarParceiro(Guid parceiroId)
    {
        if (parceiroId == Guid.Empty)
            throw new DomainException("Gerente do projeto inválido.");

        ParceiroId = parceiroId;
    }
}
