namespace ActionOrange.Application.DTOs;

public record ProjetoDto(
    Guid Id, Guid OrganizacaoId, Guid ContaId, string CodigoProjeto, string Nome, string Descricao, Guid GerenteResponsavelId,
    Guid TipoDeProjetoId, string TipoProjeto, string TipoProjetoSigla, bool ControlaCustoEVenda, string? CodigoProposta,
    bool TemArquivoProposta, decimal? CustoComercialPlanejado, decimal? ValorVenda, decimal? Impostos, decimal? MargemPlanejada,
    bool Ativo);

public record GerenteDoProjetoDto(Guid TipoGerenteId, string TipoGerenteNome, Guid ParceiroId, string ParceiroNome, bool Obrigatorio);

public record ArquivoPropostaDto(string Nome, string ContentType, long Tamanho);

public record ArquivoPropostaConteudoDto(string Nome, string ContentType, byte[] Conteudo);

/// <summary>Página do projeto: traz os nomes da conta e dos gerentes, que o Gestor não consegue consultar à parte.</summary>
/// <param name="PodeEditarCadastro">Só o Administrador altera os dados do projeto; o Gestor gerencia a equipe.</param>
public record ProjetoDetalheDto(
    Guid Id, string CodigoProjeto, string Nome, string Descricao, Guid TipoDeProjetoId, string TipoProjeto, string TipoProjetoSigla,
    bool ControlaCustoEVenda, Guid ContaId, string ContaNome, Guid GerenteResponsavelId, string GerenteNome,
    IReadOnlyList<GerenteDoProjetoDto> Gerentes, string? CodigoProposta, ArquivoPropostaDto? ArquivoProposta,
    decimal? CustoComercialPlanejado, decimal? ValorVenda, decimal? Impostos, decimal? MargemPlanejada, bool Ativo,
    bool PodeEditarCadastro);
