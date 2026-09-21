import { api } from './api';
import type { AtualizarMembroInput, MembroEquipe } from '../types/Equipe';

export interface BuscarMembrosParams {
  busca?: string;
  ativo?: boolean;
}

/** Equipe da organização ativa. Pessoas novas entram só por convite (`convitesService`). */
export const equipeService = {
  async listar(params: BuscarMembrosParams = {}): Promise<MembroEquipe[]> {
    const { data } = await api.get<MembroEquipe[]>('/api/equipe', { params });
    return data;
  },

  async atualizar(id: string, input: AtualizarMembroInput): Promise<MembroEquipe> {
    const { data } = await api.put<MembroEquipe>(`/api/equipe/${id}`, input);
    return data;
  },

  async ativar(id: string): Promise<MembroEquipe> {
    const { data } = await api.patch<MembroEquipe>(`/api/equipe/${id}/ativar`);
    return data;
  },

  async inativar(id: string): Promise<MembroEquipe> {
    const { data } = await api.patch<MembroEquipe>(`/api/equipe/${id}/inativar`);
    return data;
  },
};
