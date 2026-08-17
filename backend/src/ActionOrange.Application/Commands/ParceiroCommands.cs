using ActionOrange.Domain.Enums;

namespace ActionOrange.Application.Commands;

public sealed record CriarParceiroCommand(string Nome, string Cpf, TipoContratoParceiro TipoContrato, FuncaoParceiro Funcao, decimal CustoHora);

public sealed record AtualizarParceiroCommand(string Nome, TipoContratoParceiro TipoContrato, FuncaoParceiro Funcao, decimal CustoHora);
