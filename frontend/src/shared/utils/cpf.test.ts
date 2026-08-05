import { describe, expect, it } from 'vitest';
import { cpfErrorMessage, isValidCpf, maskCpf } from './cpf';

describe('cpf', () => {
  it('should mask digits progressively', () => {
    expect(maskCpf('111')).toBe('111');
    expect(maskCpf('111444')).toBe('111.444');
    expect(maskCpf('111444777')).toBe('111.444.777');
    expect(maskCpf('11144477735')).toBe('111.444.777-35');
  });

  it('should validate a real CPF with correct check digits', () => {
    expect(isValidCpf('111.444.777-35')).toBe(true);
  });

  it('should reject a CPF with wrong check digits', () => {
    expect(isValidCpf('111.444.777-00')).toBe(false);
  });

  it('should reject repeated-digit sequences', () => {
    expect(isValidCpf('111.111.111-11')).toBe(false);
  });

  it('should return an error message for an empty value and null for a valid one', () => {
    expect(cpfErrorMessage('')).toBe('CPF é obrigatório.');
    expect(cpfErrorMessage('111.444.777-35')).toBeNull();
  });
});
