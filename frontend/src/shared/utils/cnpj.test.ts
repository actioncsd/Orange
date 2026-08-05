import { describe, expect, it } from 'vitest';
import { cnpjErrorMessage, isValidCnpj, maskCnpj } from './cnpj';

describe('cnpj', () => {
  it('should mask numeric digits progressively', () => {
    expect(maskCnpj('11')).toBe('11');
    expect(maskCnpj('11444777')).toBe('11.444.777');
    expect(maskCnpj('11444777000161')).toBe('11.444.777/0001-61');
  });

  it('should mask alphanumeric characters (new CNPJ format)', () => {
    expect(maskCnpj('a1b2c3d4e5f668')).toBe('A1.B2C.3D4/E5F6-68');
  });

  it('should validate a real numeric CNPJ with correct check digits', () => {
    expect(isValidCnpj('11.444.777/0001-61')).toBe(true);
  });

  it('should validate a real alphanumeric CNPJ with correct check digits', () => {
    expect(isValidCnpj('A1.B2C.3D4/E5F6-68')).toBe(true);
  });

  it('should reject a CNPJ with wrong check digits', () => {
    expect(isValidCnpj('11.444.777/0001-99')).toBe(false);
  });

  it('should reject letters in the check digit positions', () => {
    expect(isValidCnpj('A1B2C3D4E5F6AB')).toBe(false);
  });

  it('should return an error message for an empty value and null for a valid one', () => {
    expect(cnpjErrorMessage('')).toBe('CNPJ é obrigatório.');
    expect(cnpjErrorMessage('11.444.777/0001-61')).toBeNull();
  });
});
