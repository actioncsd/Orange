export const PERFIS = ['Administrador', 'Gestor', 'Colaborador'] as const;

export type Perfil = 'AdminGeral' | (typeof PERFIS)[number];

export interface UsuarioAutenticado {
  id: string;
  /** Organização ativa da sessão; nula para o administrador da plataforma sem vínculo. */
  organizacaoId: string | null;
  parceiroId: string | null;
  nome: string;
  email: string;
  /** Perfil na organização ativa. */
  perfil: Perfil;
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
