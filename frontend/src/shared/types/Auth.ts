/** AdminGeral é cross-tenant e não é criável pela tela de usuários — por isso fica fora de PERFIS. */
export const PERFIS = ['Administrador', 'Gestor', 'Colaborador'] as const;

export type Perfil = 'AdminGeral' | (typeof PERFIS)[number];

export interface UsuarioAutenticado {
  id: string;
  organizacaoId: string;
  parceiroId: string | null;
  nome: string;
  email: string;
  perfil: Perfil;
}

export interface LoginResult {
  token: string;
  expiraEm: string;
  usuario: UsuarioAutenticado;
}
