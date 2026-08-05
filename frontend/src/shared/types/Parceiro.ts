export const TIPOS_CONTRATO = [
  'CltPj8Horas',
  'Estagiario6Horas',
  'Estagiario4Horas',
  'ConsultorPontual',
] as const;

export const FUNCOES_PARCEIRO = [
  'Administrativo',
  'Comercial',
  'ContasAReceber',
  'Desenvolvedor',
  'FuncionalProjetos',
  'GerenteDeProjetos',
  'Qa',
  'Auditor',
] as const;

export type TipoContratoParceiro = (typeof TIPOS_CONTRATO)[number];
export type FuncaoParceiro = (typeof FUNCOES_PARCEIRO)[number];

export const ROTULO_TIPO_CONTRATO: Record<TipoContratoParceiro, string> = {
  CltPj8Horas: 'CLT/PJ (8h/dia)',
  Estagiario6Horas: 'Estagiário (6h/dia)',
  Estagiario4Horas: 'Estagiário (4h/dia)',
  ConsultorPontual: 'Consultor Pontual',
};

export const ROTULO_FUNCAO_PARCEIRO: Record<FuncaoParceiro, string> = {
  Administrativo: 'Administrativo',
  Comercial: 'Comercial',
  ContasAReceber: 'Contas a Receber',
  Desenvolvedor: 'Desenvolvedor',
  FuncionalProjetos: 'Funcional de Projetos',
  GerenteDeProjetos: 'Gerente de Projetos',
  Qa: 'QA',
  Auditor: 'Auditor',
};

export interface Parceiro {
  id: string;
  organizacaoId: string;
  nome: string;
  cpf: string;
  tipoContrato: TipoContratoParceiro;
  funcao: FuncaoParceiro;
  custoHora: number;
  ativo: boolean;
}
