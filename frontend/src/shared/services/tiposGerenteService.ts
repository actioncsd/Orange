import { api } from './api';
import type { TipoGerente } from '../types/Configuracao';

const BASE = '/api/configuracoes/tipos-gerente';

export interface TipoGerenteInput {
  nome: string;
}

export const tiposGerenteService = {
  async listar(params: { ativo?: boolean } = {}): Promise<TipoGerente[]> {
    const { data } = await api.get<TipoGerente[]>(BASE, { params });
    return data;
  },

  async create(input: TipoGerenteInput): Promise<TipoGerente> {
    const { data } = await api.post<TipoGerente>(BASE, input);
    return data;
  },

  async update(id: string, input: TipoGerenteInput): Promise<TipoGerente> {
    const { data } = await api.put<TipoGerente>(`${BASE}/${id}`, input);
    return data;
  },

  async ativar(id: string): Promise<TipoGerente> {
    const { data } = await api.patch<TipoGerente>(`${BASE}/${id}/ativar`);
    return data;
  },

  async inativar(id: string): Promise<TipoGerente> {
    const { data } = await api.patch<TipoGerente>(`${BASE}/${id}/inativar`);
    return data;
  },

  async excluir(id: string): Promise<void> {
    await api.delete(`${BASE}/${id}`);
  },
};
