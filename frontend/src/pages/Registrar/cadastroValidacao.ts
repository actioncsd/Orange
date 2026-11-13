import { isAxiosError } from 'axios';
import { isValidCnpj } from '../../shared/utils/cnpj';
import { isValidEmail } from '../../shared/utils/emailValidation';

export interface FormState {
  cnpj: string;
  nomeOrganizacao: string;
  razaoSocial: string;
  endereco: string;
  bairro: string;
  cidade: string;
  cep: string;
  uf: string;
  emailOrganizacao: string;
  telefone: string;
  percentualImposto: string;
  nomeAdministrador: string;
  emailAdministrador: string;
  senha: string;
}

export type CampoCadastro = keyof FormState;

export interface ErroCampo {
  mensagem: string;
  /** Mostra o link "Entrar" junto à mensagem (e-mail já cadastrado). */
  linkEntrar?: boolean;
}

export type ErrosCampos = Partial<Record<CampoCadastro, ErroCampo>>;

export const MSG_OBRIGATORIO = 'Campo obrigatório.';
export const MSG_EMAIL_INVALIDO = 'Informe um e-mail válido.';
export const MSG_EMAIL_JA_USADO = 'Este e-mail já está cadastrado.';
export const MSG_CNPJ_INVALIDO = 'CNPJ inválido.';
export const MSG_CNPJ_JA_USADO = 'Já existe uma organização com este CNPJ.';
export const MSG_SENHA_CURTA = 'A senha deve ter no mínimo 8 caracteres.';
export const MSG_IMPOSTO_INVALIDO = 'Informe um valor entre 0 e 100.';
export const MSG_FALHA_GERAL = 'Não foi possível criar sua conta agora. Tente novamente.';
export const MSG_MUITAS_TENTATIVAS = 'Muitas tentativas. Aguarde um minuto.';

/** Ordem em que os campos aparecem na tela; o foco vai para o primeiro com erro. */
export const ORDEM_CAMPOS: CampoCadastro[] = [
  'cnpj', 'nomeOrganizacao', 'razaoSocial', 'endereco', 'bairro', 'cidade', 'cep', 'uf',
  'emailOrganizacao', 'telefone', 'percentualImposto', 'nomeAdministrador', 'emailAdministrador', 'senha',
];

export const VALORES_INICIAIS: FormState = {
  cnpj: '', nomeOrganizacao: '', razaoSocial: '', endereco: '', bairro: '', cidade: '', cep: '', uf: '',
  emailOrganizacao: '', telefone: '', percentualImposto: '', nomeAdministrador: '', emailAdministrador: '', senha: '',
};

export function validarCampo(campo: CampoCadastro, valores: FormState): ErroCampo | null {
  const valor = valores[campo];
  if (!valor.trim() && campo !== 'senha') return { mensagem: MSG_OBRIGATORIO };

  switch (campo) {
    case 'cnpj':
      return isValidCnpj(valor) ? null : { mensagem: MSG_CNPJ_INVALIDO };
    case 'emailOrganizacao':
    case 'emailAdministrador':
      return isValidEmail(valor) ? null : { mensagem: MSG_EMAIL_INVALIDO };
    case 'senha':
      if (!valor) return { mensagem: MSG_OBRIGATORIO };
      return valor.length < 8 ? { mensagem: MSG_SENHA_CURTA } : null;
    case 'percentualImposto': {
      const numero = Number(valor);
      return Number.isFinite(numero) && numero >= 0 && numero <= 100 ? null : { mensagem: MSG_IMPOSTO_INVALIDO };
    }
    default:
      return null;
  }
}

export function validarTodos(valores: FormState): ErrosCampos {
  const erros: ErrosCampos = {};
  for (const campo of ORDEM_CAMPOS) {
    const erro = validarCampo(campo, valores);
    if (erro) erros[campo] = erro;
  }
  return erros;
}

export function primeiroCampoComErro(erros: ErrosCampos): CampoCadastro | null {
  return ORDEM_CAMPOS.find((campo) => erros[campo]) ?? null;
}

// Nomes das propriedades do comando na API (sem diferenciar maiúsculas) -> campo do formulário.
const CAMPO_POR_PROPRIEDADE: Record<string, CampoCadastro> = {
  cnpj: 'cnpj',
  nome: 'nomeOrganizacao',
  razaosocial: 'razaoSocial',
  endereco: 'endereco',
  bairro: 'bairro',
  cidade: 'cidade',
  cep: 'cep',
  uf: 'uf',
  email: 'emailOrganizacao',
  telefone: 'telefone',
  percentualimposto: 'percentualImposto',
  nomeadministrador: 'nomeAdministrador',
  emailadministrador: 'emailAdministrador',
  senha: 'senha',
};

const ehDuplicado = (mensagem: string) => /já existe|já (está )?cadastrad/i.test(mensagem);
const ehObrigatorio = (mensagem: string) => /obrigat/i.test(mensagem);

/**
 * Traduz o erro que o servidor associou a um campo para as mensagens da tela. O e-mail e o CNPJ duplicados
 * também chegam por aqui (o back devolve { errors: { EmailAdministrador | Cnpj: [...] } }).
 */
function erroDeValidacao(campo: CampoCadastro, mensagemServidor: string): ErroCampo {
  if (ehObrigatorio(mensagemServidor)) return { mensagem: MSG_OBRIGATORIO };

  switch (campo) {
    case 'cnpj':
      return { mensagem: ehDuplicado(mensagemServidor) ? MSG_CNPJ_JA_USADO : MSG_CNPJ_INVALIDO };
    case 'emailAdministrador':
      return ehDuplicado(mensagemServidor) ? { mensagem: MSG_EMAIL_JA_USADO, linkEntrar: true } : { mensagem: MSG_EMAIL_INVALIDO };
    case 'emailOrganizacao':
      return { mensagem: MSG_EMAIL_INVALIDO };
    case 'senha':
      return { mensagem: MSG_SENHA_CURTA };
    default:
      return { mensagem: mensagemServidor };
  }
}

/**
 * Regras de negócio sem campo associado chegam como { error: "..." }; descobre a qual campo se referem pelo texto.
 * Hoje o back já devolve e-mail e CNPJ duplicados por campo; isto fica como rede de segurança.
 */
function erroDeDominio(mensagem: string): [CampoCadastro, ErroCampo] | null {
  const texto = mensagem.toLowerCase();
  const duplicado = ehDuplicado(texto);

  if (texto.includes('cnpj')) {
    return ['cnpj', { mensagem: duplicado ? MSG_CNPJ_JA_USADO : MSG_CNPJ_INVALIDO }];
  }
  if (/e-?mail/.test(texto)) {
    return ['emailAdministrador', duplicado ? { mensagem: MSG_EMAIL_JA_USADO, linkEntrar: true } : { mensagem: MSG_EMAIL_INVALIDO }];
  }
  if (texto.includes('senha')) {
    return ['senha', { mensagem: MSG_SENHA_CURTA }];
  }
  return null;
}

export interface ErroDoServidor {
  campos: ErrosCampos;
  /** Falha que não é de um campo (rede, servidor, limite de tentativas). */
  geral: string | null;
}

export function interpretarErroDoServidor(erro: unknown): ErroDoServidor {
  const campos: ErrosCampos = {};

  if (!isAxiosError(erro) || !erro.response) return { campos, geral: MSG_FALHA_GERAL };
  const { status, data } = erro.response;

  if (status === 429) return { campos, geral: MSG_MUITAS_TENTATIVAS };

  if (status === 400 && data && typeof data === 'object') {
    const { errors, error } = data as { errors?: Record<string, string[] | string>; error?: unknown };

    if (errors && typeof errors === 'object') {
      for (const [propriedade, mensagens] of Object.entries(errors)) {
        const campo = CAMPO_POR_PROPRIEDADE[propriedade.toLowerCase()];
        const mensagem = Array.isArray(mensagens) ? mensagens[0] : mensagens;
        if (campo && typeof mensagem === 'string') campos[campo] = erroDeValidacao(campo, mensagem);
      }
    }

    if (typeof error === 'string') {
      const traduzido = erroDeDominio(error);
      if (traduzido) campos[traduzido[0]] = traduzido[1];
    }
  }

  return { campos, geral: Object.keys(campos).length > 0 ? null : MSG_FALHA_GERAL };
}
