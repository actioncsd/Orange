import { api } from './api';
import type { Organizacao } from '../types/Organizacao';

export interface CreateOrganizacaoInput {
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
  percentualImposto: number;
}

export const organizacoesService = {
  /** Organização do usuário autenticado. Listar todas é exclusivo do AdminGeral. */
  async obterAtual(): Promise<Organizacao> {
    const { data } = await api.get<Organizacao>('/api/organizacoes/atual');
    return data;
  },

  async list(): Promise<Organizacao[]> {
    const { data } = await api.get<Organizacao[]>('/api/organizacoes');
    return data;
  },

  async create(input: CreateOrganizacaoInput): Promise<Organizacao> {
    const { data } = await api.post<Organizacao>('/api/organizacoes', input);
    return data;
  },

  async update(id: string, input: CreateOrganizacaoInput): Promise<Organizacao> {
    const { data } = await api.put<Organizacao>(`/api/organizacoes/${id}`, input);
    return data;
  },
};
