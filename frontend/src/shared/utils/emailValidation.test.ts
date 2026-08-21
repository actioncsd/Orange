import { describe, expect, it } from 'vitest';
import { emailErrorMessage, isValidEmail } from './emailValidation';

describe('emailValidation', () => {
  it('should accept a well-formed email', () => {
    expect(isValidEmail('usuario@dominio.com')).toBe(true);
  });

  it.each(['', 'sem-arroba.com', 'sem-dominio@', 'usuario@dominio', 'usuario@.com', 'tld-curto@dominio.c'])(
    'should reject invalid email "%s"',
    (value) => {
      expect(isValidEmail(value)).toBe(false);
    },
  );

  it('should return the required-field message for empty value', () => {
    expect(emailErrorMessage('')).toBe('Email é obrigatório.');
  });

  it('should return null for a valid email', () => {
    expect(emailErrorMessage('usuario@dominio.com')).toBeNull();
  });

  it('should return a format error for an invalid email', () => {
    expect(emailErrorMessage('invalido')).toMatch(/válido/);
  });
});
