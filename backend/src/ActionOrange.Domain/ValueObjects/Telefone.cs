using System.Text.RegularExpressions;
using ActionOrange.Domain.Exceptions;

namespace ActionOrange.Domain.ValueObjects;

public partial record Telefone
{
    public string Value { get; }

    private Telefone(string value) => Value = value;

    public static Telefone Create(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new DomainException("Telefone não pode ser vazio.");

        var digits = DigitsOnly().Replace(value, string.Empty);

        if (digits.Length is not (10 or 11))
            throw new DomainException("Telefone deve conter DDD + número (formato 00 00000-0000).");

        var ddd = digits[..2];
        var numero = digits[2..];
        var meio = numero.Length == 9 ? numero[..5] : numero[..4];
        var fim = numero.Length == 9 ? numero[5..] : numero[4..];

        return new Telefone($"{ddd} {meio}-{fim}");
    }

    [GeneratedRegex(@"\D")]
    private static partial Regex DigitsOnly();

    public override string ToString() => Value;
}
