import { api } from './api';
import type { Dashboard } from '../types/Dashboard';

export interface DashboardParams {
  dataInicio?: string;
  dataFim?: string;
  projetoId?: string;
  parceiroId?: string;
}

export const dashboardService = {
  async obter(params: DashboardParams = {}): Promise<Dashboard> {
    const { data } = await api.get<Dashboard>('/api/dashboard', { params });
    return data;
  },
};
