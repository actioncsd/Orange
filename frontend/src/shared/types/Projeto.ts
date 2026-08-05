export const TIPOS_PROJETO = ['Ams', 'ProjetoFechado', 'TeM'] as const;
export type TipoProjeto = (typeof TIPOS_PROJETO)[number];

export interface Projeto {
  id: string;
  organizacaoId: string;
  contaId: string;
  codigoProjeto: string;
  nome: string;
  descricao: string;
  gerenteResponsavelId: string;
  tipoProjeto: TipoProjeto;
  custoComercialPlanejado: number;
  valorVenda: number;
  impostos: number;
  margemPlanejada: number;
  ativo: boolean;
}
