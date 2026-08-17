using System.Text.RegularExpressions;
using ActionOrange.Domain.Exceptions;

namespace ActionOrange.Domain.ValueObjects;

public partial record Cep
{
    public string Value { get; }

    private Cep(string value) => Value = value;

    public static Cep Create(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new DomainException("CEP não pode ser vazio.");

        var digits = DigitsOnly().Replace(value, string.Empty);

        if (digits.Length != 8)
            throw new DomainException("CEP deve conter 8 dígitos (formato 00.000-000).");

        return new Cep($"{digits[..2]}.{digits[2..5]}-{digits[5..8]}");
    }

    [GeneratedRegex(@"\D")]
    private static partial Regex DigitsOnly();

    public override string ToString() => Value;
}
