import { api } from './api';
import type { Sessao } from '../types/Auth';
import type { Convite, ConviteParaAceite, EnviarConviteInput, ResultadoEnvioConvite } from '../types/Convite';

export interface AceitarComNovaContaInput {
  nome: string;
  cpf: string;
  senha: string;
  confirmarSenha: string;
}

const caminhoDoToken = (token: string) => `/api/convites/${encodeURIComponent(token)}`;

export const convitesService = {
  async enviar(input: EnviarConviteInput): Promise<ResultadoEnvioConvite> {
    const { data } = await api.post<ResultadoEnvioConvite>('/api/convites', input);
    return data;
  },

  async listar(params: { projetoId?: string; apenasPendentes?: boolean } = {}): Promise<Convite[]> {
    const { data } = await api.get<Convite[]>('/api/convites', { params });
    return data;
  },

  async reenviar(id: string): Promise<Convite> {
    const { data } = await api.patch<Convite>(`/api/convites/${id}/reenviar`);
    return data;
  },

  async cancelar(id: string): Promise<Convite> {
    const { data } = await api.patch<Convite>(`/api/convites/${id}/cancelar`);
    return data;
  },

  async obterParaAceite(token: string): Promise<ConviteParaAceite> {
    const { data } = await api.get<ConviteParaAceite>(caminhoDoToken(token));
    return data;
  },

  /** Cria a conta e já abre a sessão na organização do convite. */
  async aceitarComNovaConta(token: string, input: AceitarComNovaContaInput): Promise<Sessao> {
    const { data } = await api.post<Sessao>(`${caminhoDoToken(token)}/aceitar-nova-conta`, input);
    return data;
  },

  /** Confirma a senha da conta existente e já abre a sessão na organização do convite. */
  async aceitarComContaExistente(token: string, senha: string): Promise<Sessao> {
    const { data } = await api.post<Sessao>(`${caminhoDoToken(token)}/aceitar-conta-existente`, { senha });
    return data;
  },
};
