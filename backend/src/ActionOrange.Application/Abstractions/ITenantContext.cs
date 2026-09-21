using ActionOrange.Domain.Enums;
using ActionOrange.Domain.Exceptions;

namespace ActionOrange.Application.Abstractions;

public interface ITenantContext
{
    /// <summary>Identidade autenticada; nula em requisições anônimas.</summary>
    Guid? UsuarioId { get; }

    /// <summary>Organização ativa da sessão; <see cref="Guid.Empty"/> quando não há organização selecionada.</summary>
    Guid OrganizacaoId { get; }
    Guid? ParceiroId { get; }
    /// <summary>Perfil do membro na organização ativa; nulo quando não há organização selecionada.</summary>
    PerfilUsuario? Perfil { get; }

    bool EhAdminPlataforma { get; }

    bool TemOrganizacaoAtiva => OrganizacaoId != Guid.Empty;

    /// <summary>
    /// Garante que o recurso pertence à organização ativa. Não há exceção para o admin da plataforma: dados de tenant
    /// só são acessíveis dentro da própria organização (a gestão da plataforma trata apenas de organizações).
    /// </summary>
    void GarantirAcessoAOrganizacao(Guid organizacaoIdDoRecurso)
    {
        if (organizacaoIdDoRecurso != OrganizacaoId)
            throw new DomainException("Recurso não encontrado.");
    }
}
