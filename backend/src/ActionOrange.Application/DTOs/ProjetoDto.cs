namespace ActionOrange.Application.DTOs;

public record ProjetoDto(
    Guid Id, Guid OrganizacaoId, Guid ContaId, string CodigoProjeto, string Nome, string Descricao, Guid GerenteResponsavelId,
    string TipoProjeto, decimal CustoComercialPlanejado, decimal ValorVenda, decimal Impostos, decimal MargemPlanejada, bool Ativo);

/// <summary>Página do projeto: traz os nomes da conta e do gerente, que o Gestor não consegue consultar à parte.</summary>
/// <param name="PodeEditarCadastro">Só o Administrador altera os dados do projeto; o Gestor gerencia a equipe.</param>
public record ProjetoDetalheDto(
    Guid Id, string CodigoProjeto, string Nome, string Descricao, string TipoProjeto, Guid ContaId, string ContaNome,
    Guid GerenteResponsavelId, string GerenteNome, decimal CustoComercialPlanejado, decimal ValorVenda, decimal Impostos,
    decimal MargemPlanejada, bool Ativo, bool PodeEditarCadastro);
