namespace ActionOrange.Domain.Exceptions;

public class CampoInvalidoException(string campo, string message) : DomainException(message)
{
    public string Campo { get; } = campo;
}
