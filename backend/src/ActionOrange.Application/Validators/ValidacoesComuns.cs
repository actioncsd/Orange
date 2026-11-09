using ActionOrange.Domain.Exceptions;
using ActionOrange.Domain.ValueObjects;
using FluentValidation;

namespace ActionOrange.Application.Validators;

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

    public static IRuleBuilderOptions<T, string> CodigoDoProjeto<T>(this IRuleBuilder<T, string> regra) =>
        regra.NotEmpty().WithMessage("Código é obrigatório.")
            .Matches("^[A-Za-z0-9-]{1,20}$").WithMessage("Código deve ter até 20 caracteres, apenas letras, números e hífen.");

    public static IRuleBuilderOptions<T, string> SiglaDoTipo<T>(this IRuleBuilder<T, string> regra) =>
        regra.NotEmpty().WithMessage("Sigla é obrigatória.")
            .Matches("^[A-Za-z]{2,4}$").WithMessage("Sigla deve ter de 2 a 4 letras.");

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
