using System.Text.RegularExpressions;
using ActionOrange.Domain.Exceptions;

namespace ActionOrange.Domain.ValueObjects;

/// <summary>
/// CNPJ no novo formato alfanumérico da Receita Federal: 12 caracteres alfanuméricos (base)
/// seguidos de 2 dígitos verificadores sempre numéricos. Continua compatível com CNPJs
/// puramente numéricos, já que dígitos '0'-'9' têm o mesmo valor no algoritmo.
/// </summary>
public partial record Cnpj
{
    private static readonly int[] PesosDv1 = [5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2];
    private static readonly int[] PesosDv2 = [6, 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2];

    public string Value { get; }

    private Cnpj(string value) => Value = value;

    public static Cnpj Create(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new DomainException("CNPJ não pode ser vazio.");

        var caracteres = FormatacaoRegex().Replace(value, string.Empty).ToUpperInvariant();

        if (caracteres.Length != 14)
            throw new DomainException("CNPJ deve conter 14 caracteres (12 alfanuméricos + 2 dígitos verificadores).");

        if (!CaracteresValidosRegex().IsMatch(caracteres))
            throw new DomainException("CNPJ deve conter apenas letras e números.");

        if (!UltimosDoisSaoDigitos(caracteres))
            throw new DomainException("Os dois últimos caracteres do CNPJ devem ser dígitos numéricos.");

        // Sequências repetidas (00.000.000/0000-00, 11.111.111/1111-11, ...) satisfazem o cálculo
        // dos dígitos verificadores, então precisam ser barradas explicitamente.
        if (TodosOsCaracteresIguais(caracteres))
            throw new DomainException("CNPJ inválido.");

        if (!EhValido(caracteres))
            throw new DomainException("CNPJ inválido.");

        return new Cnpj(Format(caracteres));
    }

    private static bool UltimosDoisSaoDigitos(string caracteres)
        => char.IsAsciiDigit(caracteres[12]) && char.IsAsciiDigit(caracteres[13]);

    private static bool TodosOsCaracteresIguais(string caracteres)
    {
        for (var i = 1; i < caracteres.Length; i++)
        {
            if (caracteres[i] != caracteres[0])
                return false;
        }
        return true;
    }

    private static bool EhValido(string caracteres)
    {
        var valores = caracteres.Select(ValorCaractere).ToArray();

        var dv1 = CalcularDigitoVerificador(valores[..12], PesosDv1);
        if (dv1 != valores[12])
            return false;

        var dv2 = CalcularDigitoVerificador(valores[..13], PesosDv2);
        return dv2 == valores[13];
    }

    private static int ValorCaractere(char c) => c - '0';

    private static int CalcularDigitoVerificador(int[] valores, int[] pesos)
    {
        var soma = 0;
        for (var i = 0; i < valores.Length; i++)
            soma += valores[i] * pesos[i];

        var resto = soma % 11;
        return resto < 2 ? 0 : 11 - resto;
    }

    private static string Format(string caracteres)
        => $"{caracteres[..2]}.{caracteres[2..5]}.{caracteres[5..8]}/{caracteres[8..12]}-{caracteres[12..14]}";

    [GeneratedRegex(@"[.\-/\s]")]
    private static partial Regex FormatacaoRegex();

    [GeneratedRegex(@"^[A-Z0-9]+$")]
    private static partial Regex CaracteresValidosRegex();

    public override string ToString() => Value;
}
