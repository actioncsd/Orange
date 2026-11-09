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
        RuleFor(x => x.Nome).NotEmpty().WithMessage("Nome da organização é obrigatório.").MaximumLength(40);
        RuleFor(x => x.NomeAdministrador).NotEmpty().WithMessage("Nome é obrigatório.").MaximumLength(60);
        RuleFor(x => x.EmailAdministrador).Email();
        RuleFor(x => x.Senha).Senha();
        RuleFor(x => x.RazaoSocial!).MaximumLength(40).When(x => !string.IsNullOrWhiteSpace(x.RazaoSocial));
        RuleFor(x => x.Endereco!).MaximumLength(50).When(x => !string.IsNullOrWhiteSpace(x.Endereco));
        RuleFor(x => x.Bairro!).MaximumLength(20).When(x => !string.IsNullOrWhiteSpace(x.Bairro));
        RuleFor(x => x.Cidade!).MaximumLength(20).When(x => !string.IsNullOrWhiteSpace(x.Cidade));
        RuleFor(x => x.Cep!).Cep().When(x => !string.IsNullOrWhiteSpace(x.Cep));
        RuleFor(x => x.Uf!).Uf().When(x => !string.IsNullOrWhiteSpace(x.Uf));
        RuleFor(x => x.Email!).Email().When(x => !string.IsNullOrWhiteSpace(x.Email));
        RuleFor(x => x.Telefone!).Telefone().When(x => !string.IsNullOrWhiteSpace(x.Telefone));
        RuleFor(x => x.PercentualImposto).InclusiveBetween(0m, 100m).WithMessage("Percentual de imposto deve estar entre 0 e 100.");
    }
}
