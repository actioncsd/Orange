import { api } from './api';
import type { ApontamentoProjeto, ResumoHorasDia } from '../types/Apontamento';

export interface CreateApontamentoInput {
  parceiroId: string;
  dataApontamento: string;
  projetoId: string;
  descricaoAtividade: string;
  horasAlocadas: number;
}

export const apontamentosService = {
  async listByParceiroEData(parceiroId: string, dataInicio: string, dataFim: string): Promise<ApontamentoProjeto[]> {
    const { data } = await api.get<ApontamentoProjeto[]>('/api/apontamentos', {
      params: { parceiroId, dataInicio, dataFim },
    });
    return data;
  },

  async create(input: CreateApontamentoInput): Promise<ApontamentoProjeto> {
    const { data } = await api.post<ApontamentoProjeto>('/api/apontamentos', input);
    return data;
  },

  async resumoDia(parceiroId: string, data: string): Promise<ResumoHorasDia> {
    const { data: resumo } = await api.get<ResumoHorasDia>('/api/apontamentos/resumo-dia', {
      params: { parceiroId, data },
    });
    return resumo;
  },
};
