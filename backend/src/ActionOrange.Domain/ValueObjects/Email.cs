using System.Text.RegularExpressions;
using ActionOrange.Domain.Exceptions;

namespace ActionOrange.Domain.ValueObjects;

public partial record Email
{
    public const int TamanhoMaximo = 254;

    public string Value { get; }

    private Email(string value) => Value = value;

    public static Email Create(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new DomainException("Email não pode ser vazio.");

        var normalizado = value.Trim().ToLowerInvariant();

        if (normalizado.Length > TamanhoMaximo)
            throw new DomainException($"Email não pode exceder {TamanhoMaximo} caracteres.");

        if (!FormatoRegex().IsMatch(normalizado))
            throw new DomainException("Email inválido. Informe um endereço com domínio válido (ex.: nome@dominio.com).");

        return new Email(normalizado);
    }

    // local-parte (1-64 chars) @ um ou mais rótulos de domínio separados por ponto, terminando em um TLD alfabético (>= 2 letras).
    [GeneratedRegex(@"^(?=.{1,64}@)[A-Za-z0-9](?:[A-Za-z0-9._%+-]*[A-Za-z0-9])?@(?:[A-Za-z0-9](?:[A-Za-z0-9-]{0,61}[A-Za-z0-9])?\.)+[A-Za-z]{2,}$")]
    private static partial Regex FormatoRegex();

    public override string ToString() => Value;
}
