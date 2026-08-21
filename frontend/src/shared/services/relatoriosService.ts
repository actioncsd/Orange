import { api } from './api';
import type { RelatorioParceiro, RelatorioProjeto } from '../types/Relatorio';

export interface RelatorioProjetoParams {
  projetoId: string;
  dataInicio?: string;
  dataFim?: string;
  consultorId?: string;
}

export interface RelatorioParceiroParams {
  parceiroId?: string;
  dataInicio?: string;
  dataFim?: string;
  projetoId?: string;
}

export const relatoriosService = {
  async obterRelatorioProjeto(params: RelatorioProjetoParams): Promise<RelatorioProjeto> {
    const { data } = await api.get<RelatorioProjeto>('/api/relatorios/projeto', { params });
    return data;
  },

  async obterRelatorioParceiro(params: RelatorioParceiroParams): Promise<RelatorioParceiro> {
    const { data } = await api.get<RelatorioParceiro>('/api/relatorios/parceiro', { params });
    return data;
  },
};
