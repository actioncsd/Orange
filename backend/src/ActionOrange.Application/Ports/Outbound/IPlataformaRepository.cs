namespace ActionOrange.Application.Ports.Outbound;

/// <param name="Busca">Nome ou razão social; um CNPJ completo (14 dígitos) busca a organização exata.</param>
public record FiltroOrganizacoesPlataforma(string? Busca, bool? Ativo);

/// <summary>Organização com os números de uso que o backoffice precisa para acompanhar o tenant.</summary>
public record ResumoOrganizacaoPlataforma(
    Guid Id, string Nome, string RazaoSocial, string Cnpj, string Email, string Telefone, string Cidade, string Uf, bool Ativo,
    int MembrosAtivos, int AdministradoresAtivos, int ProjetosAtivos, DateOnly? UltimoApontamento);

public record AdministradorDaOrganizacao(string Nome, string Email, bool Ativo);

/// <summary>
/// Consultas do backoffice: atravessam todos os tenants de propósito (sem filtro de organização) e só expõem dados de
/// cadastro e contagens, nunca apontamentos, custos ou projetos de um tenant.
/// </summary>
public interface IPlataformaRepository
{
    Task<IReadOnlyList<ResumoOrganizacaoPlataforma>> ListarOrganizacoesAsync(
        FiltroOrganizacoesPlataforma filtro, CancellationToken cancellationToken = default);

    Task<ResumoOrganizacaoPlataforma?> ObterOrganizacaoAsync(Guid organizacaoId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AdministradorDaOrganizacao>> ListarAdministradoresAsync(Guid organizacaoId, CancellationToken cancellationToken = default);
}
