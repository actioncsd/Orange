import { isAxiosError } from 'axios';
import { DIGITOS_DA_SEQUENCIA, TAMANHO_MAXIMO_NOME_TIPO_PROJETO } from '../../../shared/types/Configuracao';
import type { TipoDeProjeto } from '../../../shared/types/Configuracao';

export type CampoTipoProjeto = 'nome' | 'sigla' | 'gerentes';
export type ErrosTipoProjeto = Partial<Record<CampoTipoProjeto, string>>;

export interface FormTipoProjeto {
  nome: string;
  sigla: string;
  /** Tipos de gerente marcados, com a opção "obrigatório" de cada um. */
  gerentes: { tipoGerenteId: string; obrigatorio: boolean }[];
}

export const MSG_NOME_OBRIGATORIO = 'Nome é obrigatório.';
export const MSG_NOME_LONGO = `Nome deve ter no máximo ${TAMANHO_MAXIMO_NOME_TIPO_PROJETO} caracteres.`;
export const MSG_SIGLA_INVALIDA = 'Sigla deve ter de 2 a 4 letras.';
export const MSG_SEM_GERENTE = 'Selecione ao menos um tipo de gerente.';

/** Ordem em que os campos aparecem na tela; o foco vai para o primeiro com erro. */
export const ORDEM_CAMPOS: CampoTipoProjeto[] = ['nome', 'sigla', 'gerentes'];

/** Mantém só letras, em maiúsculas, até 4 (a sigla aceita apenas letras). */
export function normalizarSigla(valor: string): string {
  return valor.replace(/[^A-Za-z]/g, '').toUpperCase().slice(0, 4);
}

export function validarTipoProjeto(form: FormTipoProjeto, siglaBloqueada = false): ErrosTipoProjeto {
  const erros: ErrosTipoProjeto = {};
  const nome = form.nome.trim();

  if (!nome) erros.nome = MSG_NOME_OBRIGATORIO;
  else if (nome.length > TAMANHO_MAXIMO_NOME_TIPO_PROJETO) erros.nome = MSG_NOME_LONGO;

  if (!siglaBloqueada && !/^[A-Za-z]{2,4}$/.test(form.sigla.trim())) erros.sigla = MSG_SIGLA_INVALIDA;

  if (form.gerentes.length === 0) erros.gerentes = MSG_SEM_GERENTE;

  return erros;
}

export function primeiroCampoComErro(erros: ErrosTipoProjeto): CampoTipoProjeto | null {
  return ORDEM_CAMPOS.find((campo) => erros[campo]) ?? null;
}

/** Erros por campo devolvidos pela API (`errors: { Nome | Sigla | Gerentes: [...] }`). */
export function errosDoServidor(erro: unknown): ErrosTipoProjeto {
  if (!isAxiosError(erro) || erro.response?.status !== 400) return {};

  const errors = (erro.response.data as { errors?: Record<string, string[] | string> } | undefined)?.errors;
  if (!errors) return {};

  const resultado: ErrosTipoProjeto = {};

  for (const [propriedade, mensagens] of Object.entries(errors)) {
    const campo = ORDEM_CAMPOS.find((c) => c === propriedade.toLowerCase());
    const mensagem = Array.isArray(mensagens) ? mensagens[0] : mensagens;
    if (campo && typeof mensagem === 'string') resultado[campo] = mensagem;
  }

  return resultado;
}

/** Prévia "Próximo código" do modal: usa a sequência já consumida pelo tipo e a sigla digitada. */
export function previaDoCodigo(sigla: string, tipo?: TipoDeProjeto | null): string | null {
  const valor = sigla.trim();
  if (!/^[A-Za-z]{2,4}$/.test(valor)) return null;

  const numero = tipo ? tipo.proximoCodigo.slice(tipo.sigla.length) : '1'.padStart(DIGITOS_DA_SEQUENCIA, '0');
  return `${valor.toUpperCase()}${numero}`;
}
