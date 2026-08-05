export const EMAIL_MAX_LENGTH = 254;

// local-parte (1-64 chars) @ um ou mais rótulos de domínio separados por ponto, terminando em um TLD alfabético (>= 2 letras).
const EMAIL_REGEX = /^(?=.{1,64}@)[A-Za-z0-9](?:[A-Za-z0-9._%+-]*[A-Za-z0-9])?@(?:[A-Za-z0-9](?:[A-Za-z0-9-]{0,61}[A-Za-z0-9])?\.)+[A-Za-z]{2,}$/;

export function isValidEmail(value: string): boolean {
  const normalizado = value.trim();
  return normalizado.length > 0 && normalizado.length <= EMAIL_MAX_LENGTH && EMAIL_REGEX.test(normalizado);
}

export function emailErrorMessage(value: string): string | null {
  if (!value.trim()) return 'Email é obrigatório.';
  if (value.trim().length > EMAIL_MAX_LENGTH) return `Email não pode exceder ${EMAIL_MAX_LENGTH} caracteres.`;
  if (!EMAIL_REGEX.test(value.trim())) return 'Informe um email válido, com domínio (ex.: nome@dominio.com).';
  return null;
}
