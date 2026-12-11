import { api } from './api';
import type { TipoDeProjeto } from '../types/Configuracao';

const BASE = '/api/configuracoes/tipos-projeto';

export interface GerenteDoTipoInput {
  tipoGerenteId: string;
  obrigatorio: boolean;
}

export interface TipoDeProjetoInput {
  nome: string;
  sigla: string;
  controlaCustoEVenda: boolean;
  gerentes: GerenteDoTipoInput[];
}

export const tiposProjetoService = {
  async listar(params: { ativo?: boolean } = {}): Promise<TipoDeProjeto[]> {
    const { data } = await api.get<TipoDeProjeto[]>(BASE, { params });
    return data;
  },

  async create(input: TipoDeProjetoInput): Promise<TipoDeProjeto> {
    const { data } = await api.post<TipoDeProjeto>(BASE, input);
    return data;
  },

  async update(id: string, input: TipoDeProjetoInput): Promise<TipoDeProjeto> {
    const { data } = await api.put<TipoDeProjeto>(`${BASE}/${id}`, input);
    return data;
  },

  async ativar(id: string): Promise<TipoDeProjeto> {
    const { data } = await api.patch<TipoDeProjeto>(`${BASE}/${id}/ativar`);
    return data;
  },

  async inativar(id: string): Promise<TipoDeProjeto> {
    const { data } = await api.patch<TipoDeProjeto>(`${BASE}/${id}/inativar`);
    return data;
  },

  async excluir(id: string): Promise<void> {
    await api.delete(`${BASE}/${id}`);
  },
};
