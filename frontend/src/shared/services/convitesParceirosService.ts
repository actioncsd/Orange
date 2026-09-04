import { api } from './api';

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
};