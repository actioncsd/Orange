namespace ActionOrange.Application.DTOs;

public record ParceiroDto(
    Guid Id, Guid OrganizacaoId, string Nome, string Cpf, string TipoContrato, string Funcao, decimal CustoHora, bool Ativo);
