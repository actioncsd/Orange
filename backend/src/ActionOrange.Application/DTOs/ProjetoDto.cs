namespace ActionOrange.Application.DTOs;

public record ProjetoDto(
    Guid Id, Guid OrganizacaoId, Guid ContaId, string CodigoProjeto, string Nome, string Descricao, Guid GerenteResponsavelId,
    string TipoProjeto, decimal CustoComercialPlanejado, decimal ValorVenda, decimal Impostos, decimal MargemPlanejada, bool Ativo);
