import { useEffect, useState } from 'react';

export function useDebouncedValue<T>(valor: T, delayMs = 300): T {
  const [valorDebounced, setValorDebounced] = useState(valor);

  useEffect(() => {
    const timer = setTimeout(() => setValorDebounced(valor), delayMs);
    return () => clearTimeout(timer);
  }, [valor, delayMs]);

  return valorDebounced;
}
