import { api } from './api';
import type { LoginResult, Perfil } from '../types/Auth';

export interface RegisterOrganizacaoInput {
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
}

export interface RegisterAdministradorInput {
  organizacaoId: string;
  nome: string;
  email: string;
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
  async login(email: string, senha: string): Promise<LoginResult> {
    const { data } = await api.post<LoginResult>('/api/auth/login', { email, senha });
    return data;
  },

  async registrarOrganizacao(input: RegisterOrganizacaoInput): Promise<{ id: string }> {
    const { data } = await api.post<{ id: string }>('/api/organizacoes', input);
    return data;
  },

  async registrarAdministrador(input: RegisterAdministradorInput): Promise<void> {
    await api.post('/api/auth/registrar-administrador', input);
  },

  async criarUsuario(input: CreateUsuarioInput) {
    const { data } = await api.post('/api/usuarios', input);
    return data;
  },
};
