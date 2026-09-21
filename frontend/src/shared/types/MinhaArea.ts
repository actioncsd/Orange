import type { ResumoHorasDia } from './Apontamento';

export interface MeuProjeto {
  organizacaoId: string;
  organizacaoNome: string;
  projetoId: string;
  codigoProjeto: string;
  projetoNome: string;
  horasPlanejadas: number;
  horasApontadas: number;
  /** Falso quando o vínculo na organização tem função administrativa. */
  podeApontar: boolean;
}

export interface MeuApontamento {
  id: string;
  organizacaoId: string;
  organizacaoNome: string;
  projetoId: string;
  codigoProjeto: string;
  projetoNome: string;
  dataApontamento: string;
  descricaoAtividade: string;
  horasAlocadas: number;
}

/** A carga horária depende do contrato em cada organização, por isso o resumo do dia é por organização. */
export interface ResumoDiaOrganizacao extends ResumoHorasDia {
  organizacaoId: string;
  organizacaoNome: string;
}

export interface RegistrarApontamentoInput {
  projetoId: string;
  dataApontamento: string;
  descricaoAtividade: string;
  horasAlocadas: number;
}
