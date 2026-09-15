export const PERFIS = ['Administrador', 'Gestor', 'Colaborador'] as const;

/** Perfil do membro dentro de uma organização. Admin da plataforma não é perfil: é a flag `ehAdminPlataforma` da sessão. */
export type Perfil = (typeof PERFIS)[number];

export interface UsuarioAutenticado {
  id: string;
  /** Organização ativa da sessão; nula para o administrador da plataforma sem vínculo. */
  organizacaoId: string | null;
  parceiroId: string | null;
  nome: string;
  email: string;
  /** Perfil na organização ativa; nulo quando não há organização selecionada. */
  perfil: Perfil | null;
}

export interface OrganizacaoDaSessao {
  id: string;
  nome: string;
  perfil: Perfil;
}

/** Sessão aberta no cookie HttpOnly: nada disso é guardado no navegador além do estado em memória. */
export interface Sessao {
  usuario: UsuarioAutenticado;
  ehAdminPlataforma: boolean;
  /** Organizações em que o usuário tem vínculo ativo (para o seletor de organização). */
  organizacoes: OrganizacaoDaSessao[];
}
