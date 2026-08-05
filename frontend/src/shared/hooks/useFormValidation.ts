import { useCallback, useState } from 'react';

export type Validador<T> = (valores: T) => Partial<Record<keyof T, string>>;

/**
 * Validação de formulário sem dependência externa: guarda os erros por campo e marca
 * quais foram "tocados" para só exibir a mensagem depois que o usuário interage.
 */
export function useFormValidation<T extends object>(validar: Validador<T>) {
  const [erros, setErros] = useState<Partial<Record<keyof T, string>>>({});
  const [tocados, setTocados] = useState<Partial<Record<keyof T, boolean>>>({});

  const marcarTocado = useCallback((campo: keyof T) => {
    setTocados((atuais) => ({ ...atuais, [campo]: true }));
  }, []);

  /** Roda todas as regras; marca tudo como tocado para revelar os erros pendentes. */
  const validarTudo = useCallback((valores: T): boolean => {
    const novosErros = validar(valores);
    setErros(novosErros);

    const todosTocados = Object.keys(valores).reduce<Partial<Record<keyof T, boolean>>>(
      (acc, chave) => ({ ...acc, [chave as keyof T]: true }),
      {},
    );
    setTocados(todosTocados);

    return Object.keys(novosErros).length === 0;
  }, [validar]);

  /** Revalida em tempo real, mas só troca a mensagem dos campos já tocados. */
  const revalidar = useCallback((valores: T) => {
    setErros(validar(valores));
  }, [validar]);

  const erroDe = useCallback(
    (campo: keyof T): string | undefined => (tocados[campo] ? erros[campo] : undefined),
    [erros, tocados],
  );

  const limpar = useCallback(() => {
    setErros({});
    setTocados({});
  }, []);

  return { erroDe, marcarTocado, validarTudo, revalidar, limpar };
}
