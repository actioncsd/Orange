using ActionOrange.Domain.Entities;
using ActionOrange.Domain.Enums;

namespace ActionOrange.Application.Ports.Outbound;

public record FiltroParceiro(string? Busca, bool? Ativo);

/// <summary>Membro da organização junto dos dados da identidade (nome completo e e-mail), quando ele tem acesso.</summary>
public record MembroDaOrganizacao(
    Guid Id, Guid? UsuarioId, string Nome, string? Email, string? Cpf, PerfilUsuario Perfil, FuncaoParceiro Funcao,
    TipoContratoParceiro TipoContrato, decimal CustoHora, bool Ativo, DateTime DataEntrada);

public interface IParceiroRepository
{
    Task AddAsync(Parceiro parceiro, CancellationToken cancellationToken = default);
    Task UpdateAsync(Parceiro parceiro, CancellationToken cancellationToken = default);
    Task<Parceiro?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Vínculo do usuário com a organização autenticada.</summary>
    Task<Parceiro?> GetByUsuarioIdAsync(Guid usuarioId, CancellationToken cancellationToken = default);

    /// <summary>Vínculos ativos do usuário em organizações ativas, de todas as organizações (usado no login).</summary>
    Task<IReadOnlyList<Parceiro>> ListarVinculosAtivosDoUsuarioAsync(Guid usuarioId, CancellationToken cancellationToken = default);

    // Organização explícita, sem o filtro de tenant da sessão: aceite de convite (anônimo) e área pessoal.
    Task<Parceiro?> GetMembroDoUsuarioNaOrganizacaoAsync(Guid organizacaoId, Guid usuarioId, CancellationToken cancellationToken = default);
    Task<Parceiro?> GetByIdNaOrganizacaoAsync(Guid organizacaoId, Guid id, CancellationToken cancellationToken = default);
    Task<Parceiro?> GetByCpfNaOrganizacaoAsync(Guid organizacaoId, string cpf, CancellationToken cancellationToken = default);

    // Equipe da organização autenticada.
    Task<IReadOnlyList<MembroDaOrganizacao>> ListarMembrosAsync(FiltroParceiro filtro, CancellationToken cancellationToken = default);
    Task<MembroDaOrganizacao?> GetMembroAsync(Guid id, CancellationToken cancellationToken = default);
    Task<int> ContarAdministradoresAtivosAsync(CancellationToken cancellationToken = default);

    /// <summary>Membros ativos, com acesso e que apontam horas, ainda sem alocação (ativa ou não) no projeto.</summary>
    Task<IReadOnlyList<MembroDaOrganizacao>> ListarDisponiveisParaProjetoAsync(Guid projetoId, CancellationToken cancellationToken = default);
}
