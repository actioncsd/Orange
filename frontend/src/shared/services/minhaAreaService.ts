import { api } from './api';
import type { MeuApontamento, MeuProjeto, RegistrarApontamentoInput, ResumoDiaOrganizacao } from '../types/MinhaArea';

/** Área pessoal: junta todas as organizações do usuário, sem depender da organização ativa. */
export const minhaAreaService = {
  async listarProjetos(): Promise<MeuProjeto[]> {
    const { data } = await api.get<MeuProjeto[]>('/api/me/projetos');
    return data;
  },

  async listarApontamentos(dataInicio: string, dataFim: string): Promise<MeuApontamento[]> {
    const { data } = await api.get<MeuApontamento[]>('/api/me/apontamentos', { params: { dataInicio, dataFim } });
    return data;
  },

  async registrarApontamento(input: RegistrarApontamentoInput): Promise<MeuApontamento> {
    const { data } = await api.post<MeuApontamento>('/api/me/apontamentos', input);
    return data;
  },

  async resumoDoDia(data: string): Promise<ResumoDiaOrganizacao[]> {
    const { data: resumo } = await api.get<ResumoDiaOrganizacao[]>('/api/me/resumo-dia', { params: { data } });
    return resumo;
  },
};
