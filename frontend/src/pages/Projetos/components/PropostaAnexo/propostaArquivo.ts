/** Regras do anexo da proposta (as mesmas do servidor, que continua validando). */
export const EXTENSOES_DA_PROPOSTA = ['.pdf', '.doc', '.docx', '.xls', '.xlsx'] as const;
export const TAMANHO_MAXIMO_DA_PROPOSTA = 10 * 1024 * 1024;

export const MSG_FORMATO_DA_PROPOSTA = 'Formato não aceito. Envie PDF, DOC, DOCX, XLS ou XLSX.';
export const MSG_TAMANHO_DA_PROPOSTA = 'O arquivo deve ter no máximo 10 MB.';
export const MSG_PROPOSTA_VAZIA = 'O arquivo está vazio.';

/** Mensagem de erro do arquivo, ou null quando ele pode ser enviado. */
export function validarArquivoDaProposta(arquivo: File): string | null {
  const nome = arquivo.name.toLowerCase();

  if (!EXTENSOES_DA_PROPOSTA.some((extensao) => nome.endsWith(extensao))) return MSG_FORMATO_DA_PROPOSTA;
  if (arquivo.size === 0) return MSG_PROPOSTA_VAZIA;
  if (arquivo.size > TAMANHO_MAXIMO_DA_PROPOSTA) return MSG_TAMANHO_DA_PROPOSTA;

  return null;
}
