import { api } from './api';
import type { OrganizacaoPlataforma, OrganizacaoPlataformaDetalhe } from '../types/Plataforma';

const rota = '/api/plataforma/organizacoes';

/** Backoffice da plataforma: só funciona para sessões com `ehAdminPlataforma`. */
export const plataformaService = {
  async listarOrganizacoes(params: { busca?: string; ativo?: boolean } = {}): Promise<OrganizacaoPlataforma[]> {
    const { data } = await api.get<OrganizacaoPlataforma[]>(rota, { params });
    return data;
  },

  async obterOrganizacao(id: string): Promise<OrganizacaoPlataformaDetalhe> {
    const { data } = await api.get<OrganizacaoPlataformaDetalhe>(`${rota}/${id}`);
    return data;
  },

  async suspender(id: string): Promise<OrganizacaoPlataforma> {
    const { data } = await api.patch<OrganizacaoPlataforma>(`${rota}/${id}/suspender`);
    return data;
  },

  async reativar(id: string): Promise<OrganizacaoPlataforma> {
    const { data } = await api.patch<OrganizacaoPlataforma>(`${rota}/${id}/reativar`);
    return data;
  },
};
