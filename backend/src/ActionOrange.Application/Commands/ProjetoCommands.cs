namespace ActionOrange.Application.Commands;

public sealed record GerenteDoProjetoInput(Guid TipoGerenteId, Guid ParceiroId);

public sealed record CriarProjetoCommand(
    Guid ContaId, string CodigoProjeto, string Nome, string Descricao, Guid TipoDeProjetoId, string? CodigoProposta,
    decimal? CustoComercialPlanejado, decimal? ValorVenda, IReadOnlyList<GerenteDoProjetoInput> Gerentes);

public sealed record AtualizarProjetoCommand(
    string CodigoProjeto, string Nome, string Descricao, Guid TipoDeProjetoId, string? CodigoProposta,
    decimal? CustoComercialPlanejado, decimal? ValorVenda, IReadOnlyList<GerenteDoProjetoInput> Gerentes);

/// <summary>Aloca na equipe do projeto alguém que já é membro da organização (quem ainda não é entra por convite).</summary>
public sealed record AdicionarNaEquipeCommand(Guid ParceiroId, int QuantidadeHorasParceiro, decimal? CustoHoraParceiroEspecifico);

public sealed record AtualizarAlocacaoCommand(int QuantidadeHorasParceiro, decimal? CustoHoraParceiroEspecifico);
