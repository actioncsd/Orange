import { api } from './api';
import type { ColaboradorDoVinculo, MatrizDeVinculos, ProjetoDoVinculo, VisaoDosVinculos } from '../types/Vinculo';

export interface BuscarVinculosParams {
  projetoId?: string;
  parceiroId?: string;
  tipoDeProjetoId?: string;
  /** Situação do vínculo. */
  ativo?: boolean;
  /** Nome do colaborador. */
  busca?: string;
  visao?: VisaoDosVinculos;
  pagina?: number;
  tamanho?: number;
}

export interface OpcoesDeVinculos {
  projetos: ProjetoDoVinculo[];
  colaboradores: ColaboradorDoVinculo[];
}

/** Limite do back (VinculoService.TamanhoMaximoDaPagina). */
const TAMANHO_MAXIMO_DA_PAGINA = 200;

async function obterMatriz(params: BuscarVinculosParams = {}): Promise<MatrizDeVinculos> {
  const { data } = await api.get<MatrizDeVinculos>('/api/vinculos', { params });
  return data;
}

export const vinculosService = {
  /** Administrador recebe todos os projetos ativos da organização; Gestor, somente os que gerencia. */
  obterMatriz,

  /** Projetos e colaboradores para os filtros. Vêm da própria matriz porque o Gestor não consulta a equipe da organização. */
  async listarOpcoes(): Promise<OpcoesDeVinculos> {
    const primeira = await obterMatriz({ pagina: 1, tamanho: TAMANHO_MAXIMO_DA_PAGINA });
    const paginasRestantes = Math.max(0, Math.ceil(primeira.totalDeLinhas / TAMANHO_MAXIMO_DA_PAGINA) - 1);
    const demais = await Promise.all(
      Array.from({ length: paginasRestantes }, (_, indice) => obterMatriz({ pagina: indice + 2, tamanho: TAMANHO_MAXIMO_DA_PAGINA })),
    );

    return {
      projetos: primeira.projetos,
      colaboradores: [primeira, ...demais].flatMap((pagina) => pagina.colaboradores),
    };
  },
};
