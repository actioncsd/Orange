using ActionOrange.Domain.Enums;

namespace ActionOrange.Application.Commands;

/// <summary>Condições do membro na organização. Nome e CPF pertencem à identidade da pessoa e não são editados aqui.</summary>
public sealed record AtualizarMembroCommand(PerfilUsuario Perfil, FuncaoParceiro Funcao, TipoContratoParceiro TipoContrato, decimal CustoHora);
