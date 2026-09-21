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

/** Página do projeto: inclui os nomes da conta e do gerente (o Gestor não consulta contas nem a equipe da organização). */
export interface ProjetoDetalhe {
  id: string;
  codigoProjeto: string;
  nome: string;
  descricao: string;
  tipoProjeto: TipoProjeto;
  contaId: string;
  contaNome: string;
  gerenteResponsavelId: string;
  gerenteNome: string;
  custoComercialPlanejado: number;
  valorVenda: number;
  impostos: number;
  margemPlanejada: number;
  ativo: boolean;
  /** Só o Administrador altera o cadastro; o Gestor gerencia a equipe. */
  podeEditarCadastro: boolean;
}
