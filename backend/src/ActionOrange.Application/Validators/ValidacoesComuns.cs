using ActionOrange.Domain.Exceptions;
using ActionOrange.Domain.ValueObjects;
using FluentValidation;

namespace ActionOrange.Application.Validators;

/// <summary>
/// Regras reaproveitadas entre os validators. Documento/e-mail delegam a validação real aos
/// Value Objects do domínio, para não existirem duas implementações do mesmo algoritmo.
/// </summary>
public static class ValidacoesComuns
{
    public static IRuleBuilderOptions<T, string> Cnpj<T>(this IRuleBuilder<T, string> regra) =>
        regra.NotEmpty().WithMessage("CNPJ é obrigatório.")
            .Must(EhCnpjValido).WithMessage("CNPJ inválido.");

    public static IRuleBuilderOptions<T, string> Cpf<T>(this IRuleBuilder<T, string> regra) =>
        regra.NotEmpty().WithMessage("CPF é obrigatório.")
            .Must(EhCpfValido).WithMessage("CPF inválido.");

    public static IRuleBuilderOptions<T, string> Email<T>(this IRuleBuilder<T, string> regra) =>
        regra.NotEmpty().WithMessage("Email é obrigatório.")
            .MaximumLength(Domain.ValueObjects.Email.TamanhoMaximo)
            .Must(EhEmailValido).WithMessage("Email inválido. Informe um endereço com domínio válido.");

    public static IRuleBuilderOptions<T, string> Telefone<T>(this IRuleBuilder<T, string> regra) =>
        regra.NotEmpty().WithMessage("Telefone é obrigatório.")
            .Must(EhTelefoneValido).WithMessage("Telefone inválido. Use o formato 00 00000-0000.");

    public static IRuleBuilderOptions<T, string> Cep<T>(this IRuleBuilder<T, string> regra) =>
        regra.NotEmpty().WithMessage("CEP é obrigatório.")
            .Must(EhCepValido).WithMessage("CEP inválido. Use o formato 00.000-000.");

    public static IRuleBuilderOptions<T, string> Uf<T>(this IRuleBuilder<T, string> regra) =>
        regra.NotEmpty().WithMessage("UF é obrigatória.")
            .Length(2).WithMessage("UF deve conter 2 posições.");

    public static IRuleBuilderOptions<T, string> Senha<T>(this IRuleBuilder<T, string> regra) =>
        regra.NotEmpty().WithMessage("Senha é obrigatória.")
            .MinimumLength(8).WithMessage("A senha deve ter no mínimo 8 caracteres.");

    private static bool EhCnpjValido(string valor) => TentarCriar(() => Domain.ValueObjects.Cnpj.Create(valor));
    private static bool EhCpfValido(string valor) => TentarCriar(() => Domain.ValueObjects.Cpf.Create(valor));
    private static bool EhEmailValido(string valor) => TentarCriar(() => Domain.ValueObjects.Email.Create(valor));
    private static bool EhTelefoneValido(string valor) => TentarCriar(() => Domain.ValueObjects.Telefone.Create(valor));
    private static bool EhCepValido(string valor) => TentarCriar(() => Domain.ValueObjects.Cep.Create(valor));

    private static bool TentarCriar(Func<object> criar)
    {
        try
        {
            criar();
            return true;
        }
        catch (DomainException)
        {
            return false;
        }
    }
}
