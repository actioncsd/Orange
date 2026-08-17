using ActionOrange.Domain.Enums;
using ActionOrange.Domain.Exceptions;

namespace ActionOrange.Application.Abstractions;

public interface ITenantContext
{
    Guid OrganizacaoId { get; }
    Guid? ParceiroId { get; }
    PerfilUsuario Perfil { get; }

    bool EhAdminGeral { get; }

    void GarantirAcessoAOrganizacao(Guid organizacaoIdDoRecurso)
    {
        if (EhAdminGeral) return;

        if (organizacaoIdDoRecurso != OrganizacaoId)
            throw new DomainException("Recurso não encontrado.");
    }
}
