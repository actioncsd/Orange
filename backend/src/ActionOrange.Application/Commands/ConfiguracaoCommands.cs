namespace ActionOrange.Application.Commands;

public sealed record CriarTipoGerenteCommand(string Nome);

public sealed record AtualizarTipoGerenteCommand(string Nome);

public sealed record GerenteDoTipoInput(Guid TipoGerenteId, bool Obrigatorio);

public sealed record CriarTipoDeProjetoCommand(
    string Nome, string Sigla, bool ControlaCustoEVenda, IReadOnlyList<GerenteDoTipoInput> Gerentes);

public sealed record AtualizarTipoDeProjetoCommand(
    string Nome, string Sigla, bool ControlaCustoEVenda, IReadOnlyList<GerenteDoTipoInput> Gerentes);
