import { isAxiosError } from 'axios';
import { TAMANHO_MAXIMO_NOME_TIPO_GERENTE } from '../../../shared/types/Configuracao';

export const MSG_NOME_OBRIGATORIO = 'Nome é obrigatório.';
export const MSG_NOME_LONGO = `Nome deve ter no máximo ${TAMANHO_MAXIMO_NOME_TIPO_GERENTE} caracteres.`;

export function validarNomeTipoGerente(nome: string): string | null {
  const valor = nome.trim();
  if (!valor) return MSG_NOME_OBRIGATORIO;
  if (valor.length > TAMANHO_MAXIMO_NOME_TIPO_GERENTE) return MSG_NOME_LONGO;
  return null;
}

/** Extrai do erro da API a mensagem do campo Nome (`errors.Nome`), se houver. */
export function erroDoCampoNome(erro: unknown): string | undefined {
  if (!isAxiosError(erro) || erro.response?.status !== 400) return undefined;

  const errors = (erro.response.data as { errors?: Record<string, string[] | string> } | undefined)?.errors;
  if (!errors) return undefined;

  const chave = Object.keys(errors).find((propriedade) => propriedade.toLowerCase() === 'nome');
  if (!chave) return undefined;

  const mensagens = errors[chave];
  return Array.isArray(mensagens) ? mensagens[0] : mensagens;
}
