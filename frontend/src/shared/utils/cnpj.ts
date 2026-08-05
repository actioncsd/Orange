const PESOS_DV1 = [5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2];
const PESOS_DV2 = [6, 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2];

function apenasCaracteresValidos(value: string): string {
  return value
    .toUpperCase()
    .replace(/[.\-/\s]/g, '')
    .replace(/[^A-Z0-9]/g, '');
}

/** Aplica a máscara mesmo com letras (novo CNPJ alfanumérico da Receita Federal). */
export function maskCnpj(value: string): string {
  const chars = apenasCaracteresValidos(value).slice(0, 14);

  if (chars.length <= 2) return chars;
  if (chars.length <= 5) return `${chars.slice(0, 2)}.${chars.slice(2)}`;
  if (chars.length <= 8) return `${chars.slice(0, 2)}.${chars.slice(2, 5)}.${chars.slice(5)}`;
  if (chars.length <= 12) return `${chars.slice(0, 2)}.${chars.slice(2, 5)}.${chars.slice(5, 8)}/${chars.slice(8)}`;
  return `${chars.slice(0, 2)}.${chars.slice(2, 5)}.${chars.slice(5, 8)}/${chars.slice(8, 12)}-${chars.slice(12)}`;
}

function valorCaractere(c: string): number {
  return c.charCodeAt(0) - '0'.charCodeAt(0);
}

function calcularDv(valores: number[], pesos: number[]): number {
  const soma = valores.reduce((acc, v, i) => acc + v * pesos[i], 0);
  const resto = soma % 11;
  return resto < 2 ? 0 : 11 - resto;
}

/** Valida CNPJ numérico tradicional e o novo formato alfanumérico (12 alfanuméricos + 2 dígitos verificadores). */
export function isValidCnpj(value: string): boolean {
  const chars = apenasCaracteresValidos(value);

  if (chars.length !== 14) return false;
  if (!/^[A-Z0-9]{12}[0-9]{2}$/.test(chars)) return false;

  // Sequências repetidas satisfazem o cálculo dos dígitos verificadores — barra explicitamente.
  if (chars.split('').every((c) => c === chars[0])) return false;

  const valores = chars.split('').map(valorCaractere);

  const dv1 = calcularDv(valores.slice(0, 12), PESOS_DV1);
  if (dv1 !== valores[12]) return false;

  const dv2 = calcularDv(valores.slice(0, 13), PESOS_DV2);
  return dv2 === valores[13];
}

export function cnpjErrorMessage(value: string): string | null {
  const chars = apenasCaracteresValidos(value);
  if (!chars) return 'CNPJ é obrigatório.';
  if (chars.length !== 14) return 'CNPJ deve conter 14 caracteres (12 alfanuméricos + 2 dígitos verificadores).';
  if (!isValidCnpj(value)) return 'CNPJ inválido.';
  return null;
}
