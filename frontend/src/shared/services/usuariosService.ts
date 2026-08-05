import { api } from './api';
import type { Perfil } from '../types/Auth';

export interface Usuario {
  id: string;
  organizacaoId: string;
  parceiroId: string | null;
  nome: string;
  email: string;
  perfil: Perfil;
  ativo: boolean;
}

export interface CreateUsuarioInput {
  parceiroId: string | null;
  nome: string;
  email: string;
  senha: string;
  perfil: Perfil;
}

export interface UpdateUsuarioInput {
  parceiroId: string | null;
  nome: string;
  perfil: Perfil;
}

export interface SearchUsuariosParams {
  busca?: string;
  ativo?: boolean;
}

export const usuariosService = {
  async search(params: SearchUsuariosParams): Promise<Usuario[]> {
    const { data } = await api.get<Usuario[]>('/api/usuarios', { params });
    return data;
  },

  async create(input: CreateUsuarioInput): Promise<Usuario> {
    const { data } = await api.post<Usuario>('/api/usuarios', input);
    return data;
  },

  async update(id: string, input: UpdateUsuarioInput): Promise<Usuario> {
    const { data } = await api.put<Usuario>(`/api/usuarios/${id}`, input);
    return data;
  },

  async ativar(id: string): Promise<Usuario> {
    const { data } = await api.patch<Usuario>(`/api/usuarios/${id}/ativar`);
    return data;
  },

  async inativar(id: string): Promise<Usuario> {
    const { data } = await api.patch<Usuario>(`/api/usuarios/${id}/inativar`);
    return data;
  },
};
