export interface TipoGerente {
  id: string;
  nome: string;
  ativo: boolean;
}

/** Limite do back (TipoGerente.TamanhoMaximoNome). */
export const TAMANHO_MAXIMO_NOME_TIPO_GERENTE = 40;

export interface GerenteDoTipo {
  tipoGerenteId: string;
  tipoGerenteNome: string;
  obrigatorio: boolean;
  tipoGerenteAtivo: boolean;
}

export interface TipoDeProjeto {
  id: string;
  nome: string;
  sigla: string;
  controlaCustoEVenda: boolean;
  /** Próximo código sugerido, ex.: PF00001. */
  proximoCodigo: string;
  ativo: boolean;
  /** Com projetos, a sigla não pode mais ser alterada e o tipo não pode ser excluído. */
  possuiProjetos: boolean;
  gerentes: GerenteDoTipo[];
}

/** Limites do back (TipoDeProjeto.TamanhoMaximoNome e DigitosDaSequencia). */
export const TAMANHO_MAXIMO_NOME_TIPO_PROJETO = 40;
export const DIGITOS_DA_SEQUENCIA = 5;
