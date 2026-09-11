import { api } from './api';
import type { LoginResult } from '../types/Auth';

export type StatusConvite =
  | 'Pendente'
  | 'Expirado'
  | 'CadastroConcluido';

export interface ConviteParceiro {
  id: string;
  projetoId: string;
  projetoNome: string;
  codigoProjeto: string;
  email: string;
  status: StatusConvite;
  dataEnvio: string;
  dataExpiracao: string;
}

export interface EnviarConviteParceiroInput {
  projetoId: string;
  email: string;
}

export interface ConviteParceiroValidado {
  email: string;
  projetoId: string;
  projetoNome: string;
  codigoProjeto: string;
  dataExpiracao: string;
}

export interface AceitarConviteParceiroInput {
  token: string;
  nome: string;
  cpf: string;
  tipoContrato:
    | 'CltPj8Horas'
    | 'Estagiario6Horas'
    | 'Estagiario4Horas'
    | 'ConsultorPontual';
  funcao:
    | 'Administrativo'
    | 'Comercial'
    | 'ContasAReceber'
    | 'Desenvolvedor'
    | 'FuncionalProjetos'
    | 'GerenteDeProjetos'
    | 'Qa'
    | 'Auditor';
  custoHora: number;
  senha: string;
  confirmarSenha: string;
}

export const convitesParceirosService = {
  async enviar(
    input: EnviarConviteParceiroInput,
  ): Promise<ConviteParceiro> {
    const { data } = await api.post<ConviteParceiro>(
      '/api/convites-parceiros',
      input,
    );

    return data;
  },

  async listar(projetoId?: string): Promise<ConviteParceiro[]> {
    const { data } = await api.get<ConviteParceiro[]>(
      '/api/convites-parceiros',
      {
        params: projetoId ? { projetoId } : undefined,
      },
    );

    return data;
  },

  async reenviar(id: string): Promise<ConviteParceiro> {
    const { data } = await api.patch<ConviteParceiro>(
      `/api/convites-parceiros/${id}/reenviar`,
    );

    return data;
  },

  async validar(token: string): Promise<ConviteParceiroValidado> {
    const { data } = await api.get<ConviteParceiroValidado>(
      `/api/convites-parceiros/validar/${encodeURIComponent(token)}`,
    );

    return data;
  },

  async aceitar(
    input: AceitarConviteParceiroInput,
  ): Promise<LoginResult> {
    const { data } = await api.post<LoginResult>(
      '/api/convites-parceiros/aceitar',
      input,
    );

    return data;
  },
};