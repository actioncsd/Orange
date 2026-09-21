import { isAxiosError } from 'axios';

/** Mensagem de erro retornada pela API (`{ error }` de regra de negócio ou `errors` de validação), ou o texto padrão. */
export function mensagemDeErro(erro: unknown, padrao: string): string {
  if (!isAxiosError(erro)) return padrao;

  const data = erro.response?.data as { error?: string; errors?: Record<string, string[]>; title?: string } | undefined;

  if (data?.errors) {
    const mensagens = Object.values(data.errors).flat().filter((mensagem) => typeof mensagem === 'string');
    if (mensagens.length > 0) return mensagens.join(' ');
  }

  return data?.error ?? padrao;
}
