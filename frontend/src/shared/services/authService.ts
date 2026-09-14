import { api } from './api';
import type { LoginResult, Perfil } from '../types/Auth';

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
  async login(email: string, senha: string): Promise<LoginResult> {
    const { data } = await api.post<LoginResult>('/api/auth/login', { email, senha });
    return data;
  },

  async cadastrarOrganizacao(input: CadastrarOrganizacaoInput): Promise<void> {
    await api.post('/api/auth/cadastro', input);
  },

  async criarUsuario(input: CreateUsuarioInput) {
    const { data } = await api.post('/api/usuarios', input);
    return data;
  },
};
