namespace ActionOrange.Application.DTOs;

public record TipoGerenteDto(Guid Id, string Nome, bool Ativo);

public record GerenteDoTipoDto(Guid TipoGerenteId, string TipoGerenteNome, bool Obrigatorio, bool TipoGerenteAtivo);

public record TipoDeProjetoDto(
    Guid Id, string Nome, string Sigla, bool ControlaCustoEVenda, string ProximoCodigo, bool Ativo, bool PossuiProjetos,
    IReadOnlyList<GerenteDoTipoDto> Gerentes);

public record ProximoCodigoDto(string Codigo);
