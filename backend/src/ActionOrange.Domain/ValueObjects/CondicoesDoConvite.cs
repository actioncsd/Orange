using ActionOrange.Domain.Enums;

namespace ActionOrange.Domain.ValueObjects;

/// <summary>
/// O que quem convida define para o convidado: perfil de acesso, função, contrato e custo na organização e, quando o
/// convite é para um projeto, a alocação inicial. O convidado nunca escolhe esses dados.
/// </summary>
public sealed record CondicoesDoConvite(
    PerfilUsuario Perfil,
    FuncaoParceiro Funcao,
    TipoContratoParceiro TipoContrato,
    decimal CustoHora,
    Guid? ProjetoId = null,
    int? HorasPlanejadas = null,
    decimal? CustoHoraEspecifico = null,
    Guid? ParceiroExistenteId = null);
