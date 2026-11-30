import { isAxiosError } from 'axios';
import type { TipoDeProjeto } from '../../../../shared/types/Configuracao';

/** Campos fixos do formulário; os gerentes usam a chave `gerente:<tipoGerenteId>`. */
export type CampoFixo = 'contaId' | 'tipoDeProjetoId' | 'codigoProjeto' | 'nome' | 'descricao' | 'codigoProposta' | 'arquivo' | 'gerentes' | 'custoComercialPlanejado' | 'valorVenda';
export type CampoProjeto = CampoFixo | `gerente:${string}`;
export type ErrosProjeto = Partial<Record<CampoProjeto, string>>;

export interface FormProjeto {
  contaId: string;
  tipoDeProjetoId: string;
  codigoProjeto: string;
  nome: string;
  descricao: string;
  codigoProposta: string;
  /** tipoGerenteId -> parceiroId escolhido ('' = nenhum). */
  gerentes: Record<string, string>;
  custoComercialPlanejado: string;
  valorVenda: string;
}

/** Limites do back (ProjetoValidators e Projeto). */
export const TAMANHO_MAXIMO = { nome: 40, descricao: 100, codigoProjeto: 20, codigoProposta: 30 } as const;

export const MSG_CONTA = 'Selecione a conta.';
export const MSG_TIPO = 'Selecione o tipo de projeto.';
export const MSG_CODIGO_OBRIGATORIO = 'Código é obrigatório.';
export const MSG_CODIGO_INVALIDO = 'Código deve ter até 20 caracteres, apenas letras, números e hífen.';
export const MSG_NOME_OBRIGATORIO = 'Nome é obrigatório.';
export const MSG_NOME_LONGO = `Nome deve ter no máximo ${TAMANHO_MAXIMO.nome} caracteres.`;
export const MSG_DESCRICAO_LONGA = `Descrição deve ter no máximo ${TAMANHO_MAXIMO.descricao} caracteres.`;
export const MSG_CODIGO_PROPOSTA_LONGO = `Código da proposta deve ter no máximo ${TAMANHO_MAXIMO.codigoProposta} caracteres.`;
export const MSG_CUSTO = 'Informe o custo comercial planejado (zero ou mais).';
export const MSG_VENDA = 'Informe o valor de venda (zero ou mais).';
export const MSG_SEM_GERENTE = 'Informe ao menos um gerente.';
export const msgGerenteObrigatorio = (nomeTipo: string) => `Informe o gerente do tipo ${nomeTipo}.`;

const CODIGO_VALIDO = /^[A-Za-z0-9-]{1,20}$/;

function valorMonetarioInvalido(valor: string): boolean {
  if (!valor.trim()) return true;
  const numero = Number(valor);
  return !Number.isFinite(numero) || numero < 0;
}

/** Ordem dos campos na tela (Conta → Tipo → Código → Nome → Descrição → Proposta → Gerentes → Custo e Venda). */
export function ordemDosCampos(tipo: TipoDeProjeto | undefined): CampoProjeto[] {
  const gerentes = (tipo?.gerentes ?? []).map((g) => `gerente:${g.tipoGerenteId}` as const);
  return ['contaId', 'tipoDeProjetoId', 'codigoProjeto', 'nome', 'descricao', 'codigoProposta', 'arquivo', ...gerentes, 'gerentes', 'custoComercialPlanejado', 'valorVenda'];
}

export function validarProjeto(form: FormProjeto, tipo: TipoDeProjeto | undefined): ErrosProjeto {
  const erros: ErrosProjeto = {};

  if (!form.contaId) erros.contaId = MSG_CONTA;
  if (!form.tipoDeProjetoId || !tipo) erros.tipoDeProjetoId = MSG_TIPO;

  const codigo = form.codigoProjeto.trim();
  if (!codigo) erros.codigoProjeto = MSG_CODIGO_OBRIGATORIO;
  else if (!CODIGO_VALIDO.test(codigo)) erros.codigoProjeto = MSG_CODIGO_INVALIDO;

  const nome = form.nome.trim();
  if (!nome) erros.nome = MSG_NOME_OBRIGATORIO;
  else if (nome.length > TAMANHO_MAXIMO.nome) erros.nome = MSG_NOME_LONGO;

  if (form.descricao.trim().length > TAMANHO_MAXIMO.descricao) erros.descricao = MSG_DESCRICAO_LONGA;
  if (form.codigoProposta.trim().length > TAMANHO_MAXIMO.codigoProposta) erros.codigoProposta = MSG_CODIGO_PROPOSTA_LONGO;

  if (tipo) {
    for (const gerente of tipo.gerentes) {
      if (gerente.obrigatorio && !form.gerentes[gerente.tipoGerenteId]) {
        erros[`gerente:${gerente.tipoGerenteId}`] = msgGerenteObrigatorio(gerente.tipoGerenteNome);
      }
    }

    const algumInformado = tipo.gerentes.some((g) => form.gerentes[g.tipoGerenteId]);
    if (!algumInformado && !tipo.gerentes.some((g) => g.obrigatorio)) erros.gerentes = MSG_SEM_GERENTE;

    if (tipo.controlaCustoEVenda) {
      if (valorMonetarioInvalido(form.custoComercialPlanejado)) erros.custoComercialPlanejado = MSG_CUSTO;
      if (valorMonetarioInvalido(form.valorVenda)) erros.valorVenda = MSG_VENDA;
    }
  }

  return erros;
}

export function primeiroCampoComErro(erros: ErrosProjeto, tipo: TipoDeProjeto | undefined): CampoProjeto | null {
  return ordemDosCampos(tipo).find((campo) => erros[campo]) ?? null;
}

// Propriedades do comando na API (sem diferenciar maiúsculas) -> campo do formulário.
const CAMPO_POR_PROPRIEDADE: Record<string, CampoFixo> = {
  contaid: 'contaId',
  tipodeprojetoid: 'tipoDeProjetoId',
  codigoprojeto: 'codigoProjeto',
  nome: 'nome',
  descricao: 'descricao',
  codigoproposta: 'codigoProposta',
  arquivo: 'arquivo',
  gerentes: 'gerentes',
  custocomercialplanejado: 'custoComercialPlanejado',
  valorvenda: 'valorVenda',
};

/** Erros por campo devolvidos pela API (`errors: { CodigoProjeto | Gerentes | ...: [...] }`). */
export function errosDoServidor(erro: unknown): ErrosProjeto {
  if (!isAxiosError(erro) || erro.response?.status !== 400) return {};

  const errors = (erro.response.data as { errors?: Record<string, string[] | string> } | undefined)?.errors;
  if (!errors) return {};

  const resultado: ErrosProjeto = {};

  for (const [propriedade, mensagens] of Object.entries(errors)) {
    // Erros de itens de lista chegam como "Gerentes[0].ParceiroId"; ficam no grupo de gerentes.
    const raiz = propriedade.split(/[.[]/)[0].toLowerCase();
    const campo = CAMPO_POR_PROPRIEDADE[raiz];
    const mensagem = Array.isArray(mensagens) ? mensagens[0] : mensagens;
    if (campo && typeof mensagem === 'string' && !resultado[campo]) resultado[campo] = mensagem;
  }

  return resultado;
}
