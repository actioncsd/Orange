import type { UsuarioAutenticado } from '../types/Auth';

/** Página de entrada da sessão: a área da organização ativa ou, sem organização, o backoffice da plataforma. */
export function paginaInicial(usuario: UsuarioAutenticado, ehAdminPlataforma: boolean): string {
  if (usuario.organizacaoId) return '/apontamentos';
  return ehAdminPlataforma ? '/plataforma' : '/login';
}
