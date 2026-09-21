namespace ActionOrange.Application.DTOs;

/// <summary>
/// Membro da organização. Nome e e-mail vêm da identidade quando há acesso; parceiros legados sem acesso
/// (<see cref="PossuiAcesso"/> falso) só têm o cadastro antigo e entram por convite.
/// </summary>
public record MembroEquipeDto(
    Guid Id, Guid? UsuarioId, string Nome, string? Email, string? Cpf, string Perfil, string Funcao, string TipoContrato,
    decimal CustoHora, bool Ativo, DateTime DataEntrada, bool PossuiAcesso);

/// <summary>Alocação de um membro na equipe de um projeto, com o consumo de horas até o momento.</summary>
/// <param name="CustoHoraEfetivo">Custo hora específico do projeto ou, sem ele, o custo hora do membro.</param>
public record AlocacaoEquipeDto(
    Guid Id, Guid ProjetoId, Guid ParceiroId, string Nome, string? Email, string Funcao, string Perfil, bool PossuiAcesso,
    bool MembroAtivo, int QuantidadeHorasParceiro, decimal? CustoHoraParceiro, decimal CustoHoraEfetivo,
    decimal CustoParceiroProjeto, decimal HorasApontadas, bool Ativo);

/// <summary>Membro ativo que ainda não faz parte da equipe do projeto.</summary>
public record MembroDisponivelDto(Guid Id, string Nome, string Funcao);
