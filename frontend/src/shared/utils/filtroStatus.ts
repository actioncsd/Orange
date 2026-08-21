import type { FiltroStatus } from '../components/FiltroToolbar/FiltroToolbar';

export function statusParaAtivo(status: FiltroStatus): boolean | undefined {
  if (status === 'ativos') return true;
  if (status === 'inativos') return false;
  return undefined;
}
