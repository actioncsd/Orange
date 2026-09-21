using ActionOrange.Application.Commands;
using FluentValidation;

namespace ActionOrange.Application.Validators;

public class CriarOrganizacaoCommandValidator : AbstractValidator<CriarOrganizacaoCommand>
{
    public CriarOrganizacaoCommandValidator()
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
        RuleFor(x => x.PercentualImposto).InclusiveBetween(0, 100).WithMessage("Percentual de imposto deve estar entre 0 e 100.");
    }
}

public class AtualizarOrganizacaoCommandValidator : AbstractValidator<AtualizarOrganizacaoCommand>
{
    public AtualizarOrganizacaoCommandValidator()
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
        RuleFor(x => x.PercentualImposto).InclusiveBetween(0, 100).WithMessage("Percentual de imposto deve estar entre 0 e 100.");
    }
}

public class LoginCommandValidator : AbstractValidator<LoginCommand>
{
    public LoginCommandValidator()
    {
        RuleFor(x => x.Email).NotEmpty().WithMessage("Email é obrigatório.");
        RuleFor(x => x.Senha).NotEmpty().WithMessage("Senha é obrigatória.");
    }
}

public class TrocarOrganizacaoCommandValidator : AbstractValidator<TrocarOrganizacaoCommand>
{
    public TrocarOrganizacaoCommandValidator()
    {
        RuleFor(x => x.OrganizacaoId).NotEmpty().WithMessage("Organização é obrigatória.");
    }
}

public class CadastrarOrganizacaoCommandValidator : AbstractValidator<CadastrarOrganizacaoCommand>
{
    public CadastrarOrganizacaoCommandValidator()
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
        RuleFor(x => x.PercentualImposto).InclusiveBetween(0, 100).WithMessage("Percentual de imposto deve estar entre 0 e 100.");
        RuleFor(x => x.NomeAdministrador).NotEmpty().MaximumLength(60);
        RuleFor(x => x.EmailAdministrador).Email();
        RuleFor(x => x.Senha).Senha();
    }
}
