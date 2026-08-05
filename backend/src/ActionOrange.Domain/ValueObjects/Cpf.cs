using System.Text.RegularExpressions;
using ActionOrange.Domain.Exceptions;

namespace ActionOrange.Domain.ValueObjects;

public partial record Cpf
{
    public string Value { get; }

    private Cpf(string value) => Value = value;

    public static Cpf Create(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new DomainException("CPF não pode ser vazio.");

        var digits = DigitsOnly().Replace(value, string.Empty);

        if (digits.Length != 11)
            throw new DomainException("CPF deve conter 11 dígitos (formato 000.000.000-00).");

        if (!EhValido(digits))
            throw new DomainException("CPF inválido.");

        return new Cpf(Format(digits));
    }

    private static bool EhValido(string digits)
    {
        if (TodosOsDigitosIguais(digits))
            return false;

        var dv1 = CalcularDigitoVerificador(digits[..9], [10, 9, 8, 7, 6, 5, 4, 3, 2]);
        if (dv1 != digits[9] - '0')
            return false;

        var dv2 = CalcularDigitoVerificador(digits[..10], [11, 10, 9, 8, 7, 6, 5, 4, 3, 2]);
        return dv2 == digits[10] - '0';
    }

    private static bool TodosOsDigitosIguais(string digits)
    {
        for (var i = 1; i < digits.Length; i++)
        {
            if (digits[i] != digits[0])
                return false;
        }
        return true;
    }

    private static int CalcularDigitoVerificador(string digits, int[] pesos)
    {
        var soma = 0;
        for (var i = 0; i < digits.Length; i++)
            soma += (digits[i] - '0') * pesos[i];

        var resto = soma % 11;
        return resto < 2 ? 0 : 11 - resto;
    }

    private static string Format(string digits)
        => $"{digits[..3]}.{digits[3..6]}.{digits[6..9]}-{digits[9..11]}";

    [GeneratedRegex(@"\D")]
    private static partial Regex DigitsOnly();

    public override string ToString() => Value;
}
