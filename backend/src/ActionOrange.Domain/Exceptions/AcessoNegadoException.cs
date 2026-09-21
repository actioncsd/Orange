namespace ActionOrange.Domain.Exceptions;

/// <summary>Regra de negócio violada por falta de permissão do usuário (a API responde 403).</summary>
public class AcessoNegadoException(string message) : DomainException(message);
