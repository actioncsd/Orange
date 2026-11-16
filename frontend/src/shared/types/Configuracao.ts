export interface TipoGerente {
  id: string;
  nome: string;
  ativo: boolean;
}

/** Limite do back (TipoGerente.TamanhoMaximoNome). */
export const TAMANHO_MAXIMO_NOME_TIPO_GERENTE = 40;
