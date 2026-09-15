import type { Perfil } from './Auth';
import type { FuncaoParceiro, TipoContratoParceiro } from './Parceiro';

export type StatusConvite = 'Pendente' | 'Expirado' | 'Aceito' | 'Cancelado';

export interface Convite {
  id: string;
  email: string;
  perfil: Perfil;
  funcao: FuncaoParceiro;
  tipoContrato: TipoContratoParceiro;
  custoHora: number;
  projetoId: string | null;
  projetoNome: string | null;
  codigoProjeto: string | null;
  horasPlanejadas: number | null;
  custoHoraEspecifico: number | null;
  status: StatusConvite;
  dataEnvio: string;
  dataExpiracao: string;
}

/** Condições definidas por quem convida; o convidado não escolhe nenhuma delas. */
export interface EnviarConviteInput {
  email: string;
  perfil: Exclude<Perfil, 'AdminGeral'>;
  funcao: FuncaoParceiro;
  tipoContrato: TipoContratoParceiro;
  custoHora: number;
  projetoId: string | null;
  horasPlanejadas: number | null;
  custoHoraEspecifico: number | null;
  /** Parceiro cadastrado sem acesso que a pessoa convidada vai assumir (mantém o histórico). */
  parceiroExistenteId?: string;
}

export interface ResultadoEnvioConvite {
  alocadoDiretamente: boolean;
  mensagem: string;
  convite: Convite | null;
}

export interface ConviteParaAceite {
  email: string;
  organizacaoNome: string;
  projetoId: string | null;
  projetoNome: string | null;
  codigoProjeto: string | null;
  perfil: Perfil;
  funcao: FuncaoParceiro;
  tipoContrato: TipoContratoParceiro;
  dataExpiracao: string;
  contaExistente: boolean;
}
