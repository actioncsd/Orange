using ActionOrange.Domain.Enums;
using ActionOrange.Domain.Exceptions;

namespace ActionOrange.Application.Abstractions;

public interface ITenantContext
{
    Guid OrganizacaoId { get; }
    Guid? ParceiroId { get; }
    /// <summary>Perfil do membro na organização ativa; nulo quando não há organização selecionada.</summary>
    PerfilUsuario? Perfil { get; }

    bool EhAdminGeral { get; }

    /// <summary>
    /// Garante que o recurso pertence à organização do usuário. Não há exceção para o AdminGeral: dados de tenant
    /// só são acessíveis dentro da própria organização (a gestão da plataforma trata apenas de organizações).
    /// </summary>
    void GarantirAcessoAOrganizacao(Guid organizacaoIdDoRecurso)
    {
        if (organizacaoIdDoRecurso != OrganizacaoId)
            throw new DomainException("Recurso não encontrado.");
    }
}
