import type { FuncaoParceiro } from './Parceiro';

/** Qual eixo ocupa as linhas da matriz; a paginação da API é sempre sobre as linhas. */
export type VisaoDosVinculos = 'PorColaborador' | 'PorProjeto';

/** Vínculo de um colaborador com um projeto: é a mesma alocação da aba Equipe do projeto. */
export interface Vinculo {
  id: string;
  projetoId: string;
  parceiroId: string;
  horasPlanejadas: number;
  horasRealizadas: number;
  saldo: number;
  /** Custos chegam nulos para quem não pode vê-los. */
  custoHoraEspecifico: number | null;
  custoHoraEfetivo: number | null;
  custoPlanejado: number | null;
  ativo: boolean;
}

export interface ProjetoDoVinculo {
  id: string;
  codigoProjeto: string;
  nome: string;
  tipoDeProjetoId: string;
  tipoProjeto: string;
  controlaCustoEVenda: boolean;
  horasPlanejadas: number;
  horasRealizadas: number;
  saldo: number;
  custoPlanejado: number | null;
}

export interface ColaboradorDoVinculo {
  id: string;
  nome: string;
  funcao: FuncaoParceiro;
  custoHora: number | null;
  horasPlanejadas: number;
  horasRealizadas: number;
  saldo: number;
  custoPlanejado: number | null;
}

export interface MatrizDeVinculos {
  projetos: ProjetoDoVinculo[];
  colaboradores: ColaboradorDoVinculo[];
  vinculos: Vinculo[];
  horasPlanejadasTotais: number;
  horasRealizadasTotais: number;
  saldoTotal: number;
  pagina: number;
  tamanho: number;
  totalDeLinhas: number;
}
