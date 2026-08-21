using ActionOrange.Domain.Enums;

namespace ActionOrange.Application.Commands;

public sealed record CriarProjetoCommand(
    Guid ContaId, string CodigoProjeto, string Nome, string Descricao, Guid GerenteResponsavelId,
    TipoProjeto TipoProjeto, decimal CustoComercialPlanejado, decimal ValorVenda);

public sealed record AtualizarProjetoCommand(
    string CodigoProjeto, string Nome, string Descricao, Guid GerenteResponsavelId,
    TipoProjeto TipoProjeto, decimal CustoComercialPlanejado, decimal ValorVenda);

public sealed record CriarPlanejamentoCommand(Guid ParceiroId, int QuantidadeHorasParceiro, decimal? CustoHoraParceiroEspecifico);

public sealed record AtualizarPlanejamentoCommand(int QuantidadeHorasParceiro, decimal? CustoHoraParceiroEspecifico);
