import { describe, expect, it } from 'vitest';
import type { UsuarioAutenticado } from '../types/Auth';
import { paginaInicial } from './paginaInicial';

function usuarioDa(organizacaoId: string | null) {
  return { organizacaoId } as unknown as UsuarioAutenticado;
}

describe('paginaInicial', () => {
  it('should send a user with an active organization to the hours page, not back to the public root', () => {
    expect(paginaInicial(usuarioDa('org-1'), false)).toBe('/apontamentos');
  });

  it('should send a platform admin without an organization to the backoffice', () => {
    expect(paginaInicial(usuarioDa(null), true)).toBe('/plataforma');
  });

  it('should send a user without organization and without platform access to the login', () => {
    expect(paginaInicial(usuarioDa(null), false)).toBe('/login');
  });
});