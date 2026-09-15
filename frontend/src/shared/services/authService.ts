import { api, definirTokenCsrf } from './api';
import type { Perfil, Sessao } from '../types/Auth';

export interface CadastrarOrganizacaoInput {
  cnpj: string;
  nome: string;
  razaoSocial: string;
  endereco: string;
  bairro: string;
  cidade: string;
  cep: string;
  uf: string;
  email: string;
  telefone: string;
  percentualImposto: number;
  nomeAdministrador: string;
  emailAdministrador: string;
  senha: string;
}

export interface CreateUsuarioInput {
  organizacaoId: string;
  parceiroId: string | null;
  nome: string;
  email: string;
  senha: string;
  perfil: Perfil;
}

export const authService = {
  /** Busca o token antiforgery da identidade atual (anônima ou autenticada). */
  async obterTokenCsrf(): Promise<void> {
    const { data } = await api.get<{ token: string }>('/api/auth/csrf');
    definirTokenCsrf(data.token);
  },

  async obterSessao(): Promise<Sessao> {
    const { data } = await api.get<Sessao>('/api/auth/me');
    return data;
  },

  async login(email: string, senha: string): Promise<Sessao> {
    const { data } = await api.post<Sessao>('/api/auth/login', { email, senha });
    return data;
  },

  async logout(): Promise<void> {
    await api.post('/api/auth/logout');
  },

  async trocarOrganizacao(organizacaoId: string): Promise<Sessao> {
    const { data } = await api.post<Sessao>('/api/auth/trocar-organizacao', { organizacaoId });
    return data;
  },

  /** Cria a organização e já abre a sessão do administrador. */
  async cadastrarOrganizacao(input: CadastrarOrganizacaoInput): Promise<void> {
    await api.post('/api/auth/cadastro', input);
  },

  async criarUsuario(input: CreateUsuarioInput) {
    const { data } = await api.post('/api/usuarios', input);
    return data;
  },
};
