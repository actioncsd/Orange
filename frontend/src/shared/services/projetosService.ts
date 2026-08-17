import { api } from './api';
import type { Projeto, TipoProjeto } from '../types/Projeto';
import type { PlanejamentoProjeto } from '../types/PlanejamentoProjeto';

export interface CreateProjetoInput {
  contaId: string;
  codigoProjeto: string;
  nome: string;
  descricao: string;
  gerenteResponsavelId: string;
  tipoProjeto: TipoProjeto;
  custoComercialPlanejado: number;
  valorVenda: number;
}

export type UpdateProjetoInput = Omit<CreateProjetoInput, 'contaId'>;

export interface SearchProjetosParams {
  contaId?: string;
  busca?: string;
  ativo?: boolean;
}

export interface CriarPlanejamentoInput {
  parceiroId: string;
  quantidadeHorasParceiro: number;
  custoHoraParceiroEspecifico?: number | null;
}

export interface AtualizarPlanejamentoInput {
  quantidadeHorasParceiro: number;
  custoHoraParceiroEspecifico?: number | null;
}

export const projetosService = {
  async search(params: SearchProjetosParams): Promise<Projeto[]> {
    const { data } = await api.get<Projeto[]>('/api/projetos', { params });
    return data;
  },

  async create(input: CreateProjetoInput): Promise<Projeto> {
    const { data } = await api.post<Projeto>('/api/projetos', input);
    return data;
  },

  async update(id: string, input: UpdateProjetoInput): Promise<Projeto> {
    const { data } = await api.put<Projeto>(`/api/projetos/${id}`, input);
    return data;
  },

  async ativar(id: string): Promise<Projeto> {
    const { data } = await api.patch<Projeto>(`/api/projetos/${id}/ativar`);
    return data;
  },

  async inativar(id: string): Promise<Projeto> {
    const { data } = await api.patch<Projeto>(`/api/projetos/${id}/inativar`);
    return data;
  },

  async listPlanejamentos(projetoId: string): Promise<PlanejamentoProjeto[]> {
    const { data } = await api.get<PlanejamentoProjeto[]>(`/api/projetos/${projetoId}/planejamentos`);
    return data;
  },

  async criarPlanejamento(projetoId: string, input: CriarPlanejamentoInput): Promise<PlanejamentoProjeto> {
    const { data } = await api.post<PlanejamentoProjeto>(`/api/projetos/${projetoId}/planejamentos`, input);
    return data;
  },

  async atualizarPlanejamento(planejamentoId: string, input: AtualizarPlanejamentoInput): Promise<PlanejamentoProjeto> {
    const { data } = await api.put<PlanejamentoProjeto>(`/api/projetos/planejamentos/${planejamentoId}`, input);
    return data;
  },

  async ativarPlanejamento(planejamentoId: string): Promise<PlanejamentoProjeto> {
    const { data } = await api.patch<PlanejamentoProjeto>(`/api/projetos/planejamentos/${planejamentoId}/ativar`);
    return data;
  },

  async inativarPlanejamento(planejamentoId: string): Promise<PlanejamentoProjeto> {
    const { data } = await api.patch<PlanejamentoProjeto>(`/api/projetos/planejamentos/${planejamentoId}/inativar`);
    return data;
  },
};
