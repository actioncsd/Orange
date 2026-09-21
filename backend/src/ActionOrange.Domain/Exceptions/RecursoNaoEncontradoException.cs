namespace ActionOrange.Domain.Exceptions;

/// <summary>
/// Recurso inexistente ou de outra organização (a API responde 404). A mensagem não distingue os dois casos, para não
/// revelar dados de outros tenants.
/// </summary>
public class RecursoNaoEncontradoException(string message) : DomainException(message);
