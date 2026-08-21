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

        CreateMap<BuscaAtivoQuery, FiltroParceiro>()
            .ForCtorParam("OrganizacaoId", opt => opt.MapFrom(_ => (Guid?)null));

        CreateMap<BuscaAtivoQuery, FiltroUsuario>()
            .ForCtorParam("OrganizacaoId", opt => opt.MapFrom(_ => Guid.Empty));

        CreateMap<BuscarProjetosQuery, FiltroProjeto>();

        CreateMap<ListarApontamentosQuery, FiltroApontamento>()
            .ForCtorParam("OrganizacaoId", opt => opt.MapFrom(_ => (Guid?)null));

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

        CreateMap<Parceiro, ParceiroDto>()
            .ForMember(d => d.Cpf, opt => opt.MapFrom(s => s.Cpf.Value))
            .ForMember(d => d.TipoContrato, opt => opt.MapFrom(s => s.TipoContrato.ToString()))
            .ForMember(d => d.Funcao, opt => opt.MapFrom(s => s.Funcao.ToString()));

        CreateMap<Projeto, ProjetoDto>()
            .ForMember(d => d.TipoProjeto, opt => opt.MapFrom(s => s.TipoProjeto.ToString()));

        CreateMap<PlanejamentoProjeto, PlanejamentoProjetoDto>();

        CreateMap<ApontamentoProjeto, ApontamentoProjetoDto>();

        CreateMap<Usuario, UsuarioDto>()
            .ForMember(d => d.Email, opt => opt.MapFrom(s => s.Email.Value))
            .ForMember(d => d.Perfil, opt => opt.MapFrom(s => s.Perfil.ToString()));
    }
}
