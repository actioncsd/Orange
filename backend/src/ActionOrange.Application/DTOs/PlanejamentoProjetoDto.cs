namespace ActionOrange.Application.DTOs;

public record PlanejamentoProjetoDto(
    Guid Id, Guid OrganizacaoId, Guid ProjetoId, Guid ParceiroId,
    decimal? CustoHoraParceiro, int QuantidadeHorasParceiro, decimal CustoParceiroProjeto, bool Ativo);
