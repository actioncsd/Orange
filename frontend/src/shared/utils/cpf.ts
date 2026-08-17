function apenasDigitos(value: string): string {
  return value.replace(/\D/g, '');
}

export function maskCpf(value: string): string {
  const digits = apenasDigitos(value).slice(0, 11);

  if (digits.length <= 3) return digits;
  if (digits.length <= 6) return `${digits.slice(0, 3)}.${digits.slice(3)}`;
  if (digits.length <= 9) return `${digits.slice(0, 3)}.${digits.slice(3, 6)}.${digits.slice(6)}`;
  return `${digits.slice(0, 3)}.${digits.slice(3, 6)}.${digits.slice(6, 9)}-${digits.slice(9)}`;
}

function calcularDv(digits: number[], pesos: number[]): number {
  const soma = digits.reduce((acc, digito, i) => acc + digito * pesos[i], 0);
  const resto = soma % 11;
  return resto < 2 ? 0 : 11 - resto;
}

export function isValidCpf(value: string): boolean {
  const digits = apenasDigitos(value);

  if (digits.length !== 11) return false;
  if (digits.split('').every((d) => d === digits[0])) return false;

  const numeros = digits.split('').map(Number);

  const dv1 = calcularDv(numeros.slice(0, 9), [10, 9, 8, 7, 6, 5, 4, 3, 2]);
  if (dv1 !== numeros[9]) return false;

  const dv2 = calcularDv(numeros.slice(0, 10), [11, 10, 9, 8, 7, 6, 5, 4, 3, 2]);
  return dv2 === numeros[10];
}

export function cpfErrorMessage(value: string): string | null {
  const digits = apenasDigitos(value);
  if (!digits) return 'CPF é obrigatório.';
  if (digits.length !== 11) return 'CPF deve conter 11 dígitos.';
  if (!isValidCpf(value)) return 'CPF inválido.';
  return null;
}
