import { api } from './api';
import type { Projeto, ProjetoDetalhe } from '../types/Projeto';
import type { AdicionarNaEquipeInput, AlocacaoEquipe, AtualizarAlocacaoInput, MembroDisponivel } from '../types/Equipe';

export interface GerenteDoProjetoInput {
  tipoGerenteId: string;
  /** Membro da organização com função de gerente. */
  parceiroId: string;
}

export interface CreateProjetoInput {
  contaId: string;
  codigoProjeto: string;
  nome: string;
  descricao: string;
  tipoDeProjetoId: string;
  codigoProposta: string | null;
  /** Só são enviados quando o tipo controla custo e venda; nos demais vão nulos. */
  custoComercialPlanejado: number | null;
  valorVenda: number | null;
  gerentes: GerenteDoProjetoInput[];
}

export type UpdateProjetoInput = Omit<CreateProjetoInput, 'contaId'>;

export interface SearchProjetosParams {
  contaId?: string;
  busca?: string;
  ativo?: boolean;
}

const caminhoDaEquipe = (projetoId: string) => `/api/projetos/${projetoId}/equipe`;

export const projetosService = {
  /** Administrador recebe todos os projetos da organização; Gestor, somente os que gerencia. */
  async search(params: SearchProjetosParams): Promise<Projeto[]> {
    const { data } = await api.get<Projeto[]>('/api/projetos', { params });
    return data;
  },

  async obter(id: string): Promise<ProjetoDetalhe> {
    const { data } = await api.get<ProjetoDetalhe>(`/api/projetos/${id}`);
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

  async listarEquipe(projetoId: string): Promise<AlocacaoEquipe[]> {
    const { data } = await api.get<AlocacaoEquipe[]>(caminhoDaEquipe(projetoId));
    return data;
  },

  async listarDisponiveis(projetoId: string): Promise<MembroDisponivel[]> {
    const { data } = await api.get<MembroDisponivel[]>(`${caminhoDaEquipe(projetoId)}/disponiveis`);
    return data;
  },

  async adicionarNaEquipe(projetoId: string, input: AdicionarNaEquipeInput): Promise<AlocacaoEquipe> {
    const { data } = await api.post<AlocacaoEquipe>(caminhoDaEquipe(projetoId), input);
    return data;
  },

  async atualizarAlocacao(projetoId: string, alocacaoId: string, input: AtualizarAlocacaoInput): Promise<AlocacaoEquipe> {
    const { data } = await api.put<AlocacaoEquipe>(`${caminhoDaEquipe(projetoId)}/${alocacaoId}`, input);
    return data;
  },

  async ativarAlocacao(projetoId: string, alocacaoId: string): Promise<AlocacaoEquipe> {
    const { data } = await api.patch<AlocacaoEquipe>(`${caminhoDaEquipe(projetoId)}/${alocacaoId}/ativar`);
    return data;
  },

  async inativarAlocacao(projetoId: string, alocacaoId: string): Promise<AlocacaoEquipe> {
    const { data } = await api.patch<AlocacaoEquipe>(`${caminhoDaEquipe(projetoId)}/${alocacaoId}/inativar`);
    return data;
  },
};
