export const PERFIS = ['Administrador', 'Gestor', 'Colaborador'] as const;

export type Perfil = 'AdminGeral' | (typeof PERFIS)[number];

export interface UsuarioAutenticado {
  id: string;
  /** Organização ativa da sessão; nula para o administrador da plataforma sem vínculo. */
  organizacaoId: string | null;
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
