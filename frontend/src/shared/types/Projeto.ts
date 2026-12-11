/**
 * O tipo do projeto vem das Configurações da organização (US-03). Projetos de tipos que não controlam custo e venda
 * chegam com os valores nulos.
 */
export interface Projeto {
  id: string;
  organizacaoId: string;
  contaId: string;
  codigoProjeto: string;
  nome: string;
  descricao: string;
  /** Gerente principal (o do primeiro tipo de gerente obrigatório); a lista completa vem no detalhe. */
  gerenteResponsavelId: string;
  tipoDeProjetoId: string;
  /** Nome do tipo de projeto. */
  tipoProjeto: string;
  tipoProjetoSigla: string;
  controlaCustoEVenda: boolean;
  codigoProposta: string | null;
  temArquivoProposta: boolean;
  custoComercialPlanejado: number | null;
  valorVenda: number | null;
  impostos: number | null;
  margemPlanejada: number | null;
  ativo: boolean;
}

/** Um gerente do projeto, para um dos tipos de gerente exigidos pelo tipo de projeto. */
export interface GerenteDoProjeto {
  tipoGerenteId: string;
  tipoGerenteNome: string;
  parceiroId: string;
  parceiroNome: string;
  obrigatorio: boolean;
}

export interface ArquivoProposta {
  nome: string;
  contentType: string;
  tamanho: number;
}

/** Página do projeto: inclui os nomes da conta e dos gerentes (o Gestor não consulta contas nem a equipe da organização). */
export interface ProjetoDetalhe {
  id: string;
  codigoProjeto: string;
  nome: string;
  descricao: string;
  tipoDeProjetoId: string;
  tipoProjeto: string;
  tipoProjetoSigla: string;
  controlaCustoEVenda: boolean;
  contaId: string;
  contaNome: string;
  gerenteResponsavelId: string;
  gerenteNome: string;
  gerentes: GerenteDoProjeto[];
  codigoProposta: string | null;
  arquivoProposta: ArquivoProposta | null;
  custoComercialPlanejado: number | null;
  valorVenda: number | null;
  impostos: number | null;
  margemPlanejada: number | null;
  ativo: boolean;
  /** Só o Administrador altera o cadastro; o Gestor gerencia a equipe. */
  podeEditarCadastro: boolean;
}
