using ActionOrange.Domain.Enums;
using ActionOrange.Domain.Exceptions;

namespace ActionOrange.Application.Abstractions;

/// <summary>
/// Identidade do chamador autenticado, resolvida a partir do token — nunca de um parâmetro
/// vindo do cliente. É a única fonte de verdade sobre "de qual organização" uma requisição parte,
/// usada tanto pelos Services quanto pelo Global Query Filter do EF Core.
/// </summary>
public interface ITenantContext
{
    Guid OrganizacaoId { get; }
    Guid? ParceiroId { get; }
    PerfilUsuario Perfil { get; }

    /// <summary>Único perfil autorizado a atravessar organizações.</summary>
    bool EhAdminGeral { get; }

    /// <summary>Lança DomainException se o recurso pertencer a outra organização e o chamador não for AdminGeral.</summary>
    void GarantirAcessoAOrganizacao(Guid organizacaoIdDoRecurso)
    {
        if (EhAdminGeral) return;

        if (organizacaoIdDoRecurso != OrganizacaoId)
            throw new DomainException("Recurso não encontrado.");
    }
}
