using ActionOrange.Application.Commands;
using FluentValidation;

namespace ActionOrange.Application.Validators;

public class CriarContaCommandValidator : AbstractValidator<CriarContaCommand>
{
    public CriarContaCommandValidator()
    {
        RuleFor(x => x.Cnpj).Cnpj();
        RuleFor(x => x.Nome).NotEmpty().MaximumLength(40);
        RuleFor(x => x.RazaoSocial).NotEmpty().MaximumLength(40);
        RuleFor(x => x.Endereco).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Bairro).NotEmpty().MaximumLength(20);
        RuleFor(x => x.Cidade).NotEmpty().MaximumLength(20);
        RuleFor(x => x.Cep).Cep();
        RuleFor(x => x.Uf).Uf();
        RuleFor(x => x.Email).Email();
        RuleFor(x => x.Telefone).Telefone();
    }
}

public class AtualizarContaCommandValidator : AbstractValidator<AtualizarContaCommand>
{
    public AtualizarContaCommandValidator()
    {
        RuleFor(x => x.Nome).NotEmpty().MaximumLength(40);
        RuleFor(x => x.RazaoSocial).NotEmpty().MaximumLength(40);
        RuleFor(x => x.Endereco).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Bairro).NotEmpty().MaximumLength(20);
        RuleFor(x => x.Cidade).NotEmpty().MaximumLength(20);
        RuleFor(x => x.Cep).Cep();
        RuleFor(x => x.Uf).Uf();
        RuleFor(x => x.Email).Email();
        RuleFor(x => x.Telefone).Telefone();
    }
}
