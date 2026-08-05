import { api } from './api';
import type { Conta } from '../types/Conta';

export interface CreateContaInput {
  cnpj: string;
  nome: string;
  razaoSocial: string;
  endereco: string;
  bairro: string;
  cidade: string;
  cep: string;
  uf: string;
  email: string;
  telefone: string;
}

export type UpdateContaInput = Omit<CreateContaInput, 'cnpj'>;

export interface SearchContasParams {
  busca?: string;
  ativo?: boolean;
}

export const contasService = {
  async search(params: SearchContasParams): Promise<Conta[]> {
    const { data } = await api.get<Conta[]>('/api/contas', { params });
    return data;
  },

  async create(input: CreateContaInput): Promise<Conta> {
    const { data } = await api.post<Conta>('/api/contas', input);
    return data;
  },

  async update(id: string, input: UpdateContaInput): Promise<Conta> {
    const { data } = await api.put<Conta>(`/api/contas/${id}`, input);
    return data;
  },

  async ativar(id: string): Promise<Conta> {
    const { data } = await api.patch<Conta>(`/api/contas/${id}/ativar`);
    return data;
  },

  async inativar(id: string): Promise<Conta> {
    const { data } = await api.patch<Conta>(`/api/contas/${id}/inativar`);
    return data;
  },
};
