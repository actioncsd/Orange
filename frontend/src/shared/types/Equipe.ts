import type { Perfil } from './Auth';
import type { FuncaoParceiro, TipoContratoParceiro } from './Parceiro';

export type PerfilDeOrganizacao = Exclude<Perfil, 'AdminGeral'>;

/** Membro da organização ativa. Sem acesso = parceiro cadastrado antes dos convites, que precisa ser convidado. */
export interface MembroEquipe {
  id: string;
  usuarioId: string | null;
  nome: string;
  email: string | null;
  cpf: string | null;
  perfil: PerfilDeOrganizacao;
  funcao: FuncaoParceiro;
  tipoContrato: TipoContratoParceiro;
  custoHora: number;
  ativo: boolean;
  dataEntrada: string;
  possuiAcesso: boolean;
}

export interface AtualizarMembroInput {
  perfil: PerfilDeOrganizacao;
  funcao: FuncaoParceiro;
  tipoContrato: TipoContratoParceiro;
  custoHora: number;
}

/** Alocação de um membro na equipe de um projeto. */
export interface AlocacaoEquipe {
  id: string;
  projetoId: string;
  parceiroId: string;
  nome: string;
  email: string | null;
  funcao: FuncaoParceiro;
  perfil: PerfilDeOrganizacao;
  possuiAcesso: boolean;
  membroAtivo: boolean;
  quantidadeHorasParceiro: number;
  custoHoraParceiro: number | null;
  custoHoraEfetivo: number;
  custoParceiroProjeto: number;
  horasApontadas: number;
  ativo: boolean;
}

export interface MembroDisponivel {
  id: string;
  nome: string;
  funcao: FuncaoParceiro;
}

export interface AdicionarNaEquipeInput {
  parceiroId: string;
  quantidadeHorasParceiro: number;
  custoHoraParceiroEspecifico: number | null;
}

export type AtualizarAlocacaoInput = Omit<AdicionarNaEquipeInput, 'parceiroId'>;
