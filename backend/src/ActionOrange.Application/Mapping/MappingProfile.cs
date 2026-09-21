using ActionOrange.Application.Commands;
using ActionOrange.Application.DTOs;
using ActionOrange.Application.Ports.Outbound;
using ActionOrange.Application.Queries;
using ActionOrange.Domain.Entities;
using ActionOrange.Domain.ValueObjects;
using AutoMapper;

namespace ActionOrange.Application.Mapping;

public class MappingProfile : Profile
{
    public MappingProfile()
    {
        CreateMap<CriarOrganizacaoCommand, Organizacao>()
            .ConvertUsing(s => Organizacao.Create(
                s.Cnpj,
                EnderecoContato.Create(s.Nome, s.RazaoSocial, s.Endereco, s.Bairro, s.Cidade, s.Cep, s.Uf, s.Email, s.Telefone),
                s.PercentualImposto));

        CreateMap<BuscaAtivoQuery, FiltroConta>()
            .ForCtorParam("OrganizacaoId", opt => opt.MapFrom(_ => (Guid?)null));

        CreateMap<BuscarProjetosQuery, FiltroProjeto>()
            .ForCtorParam("GerenteResponsavelId", opt => opt.MapFrom(_ => (Guid?)null));

        CreateMap<Organizacao, OrganizacaoDto>()
            .ForMember(d => d.Cnpj, opt => opt.MapFrom(s => s.Cnpj.Value))
            .ForMember(d => d.Cep, opt => opt.MapFrom(s => s.Cep.Value))
            .ForMember(d => d.Email, opt => opt.MapFrom(s => s.Email.Value))
            .ForMember(d => d.Telefone, opt => opt.MapFrom(s => s.Telefone.Value));

        CreateMap<Conta, ContaDto>()
            .ForMember(d => d.Cnpj, opt => opt.MapFrom(s => s.Cnpj.Value))
            .ForMember(d => d.Cep, opt => opt.MapFrom(s => s.Cep.Value))
            .ForMember(d => d.Email, opt => opt.MapFrom(s => s.Email.Value))
            .ForMember(d => d.Telefone, opt => opt.MapFrom(s => s.Telefone.Value));

        CreateMap<Projeto, ProjetoDto>()
            .ForMember(d => d.TipoProjeto, opt => opt.MapFrom(s => s.TipoProjeto.ToString()));
    }
}
