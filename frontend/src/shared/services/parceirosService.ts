import { api } from './api';
import type { FuncaoParceiro, Parceiro, TipoContratoParceiro } from '../types/Parceiro';
import type { Projeto } from '../types/Projeto';

export interface CreateParceiroInput {
  nome: string;
  cpf: string;
  tipoContrato: TipoContratoParceiro;
  funcao: FuncaoParceiro;
  custoHora: number;
}

export type UpdateParceiroInput = Omit<CreateParceiroInput, 'cpf'>;

export interface SearchParceirosParams {
  busca?: string;
  ativo?: boolean;
}

export const parceirosService = {
  async search(params: SearchParceirosParams): Promise<Parceiro[]> {
    const { data } = await api.get<Parceiro[]>('/api/parceiros', { params });
    return data;
  },

  async create(input: CreateParceiroInput): Promise<Parceiro> {
    const { data } = await api.post<Parceiro>('/api/parceiros', input);
    return data;
  },

  async update(id: string, input: UpdateParceiroInput): Promise<Parceiro> {
    const { data } = await api.put<Parceiro>(`/api/parceiros/${id}`, input);
    return data;
  },

  async ativar(id: string): Promise<Parceiro> {
    const { data } = await api.patch<Parceiro>(`/api/parceiros/${id}/ativar`);
    return data;
  },

  async inativar(id: string): Promise<Parceiro> {
    const { data } = await api.patch<Parceiro>(`/api/parceiros/${id}/inativar`);
    return data;
  },

  async listProjetosVinculados(parceiroId: string): Promise<Projeto[]> {
    const { data } = await api.get<Projeto[]>(`/api/parceiros/${parceiroId}/projetos-vinculados`);
    return data;
  },
};
