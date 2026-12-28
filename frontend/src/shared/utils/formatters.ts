const formatadorMoeda = new Intl.NumberFormat('pt-BR', { style: 'currency', currency: 'BRL' });
const formatadorData = new Intl.DateTimeFormat('pt-BR', { day: '2-digit', month: '2-digit' });
const formatadorDataCompleta = new Intl.DateTimeFormat('pt-BR', {
  day: '2-digit',
  month: '2-digit',
  year: 'numeric',
  timeZone: 'UTC',
});

/** Valores ausentes (ex.: projeto de tipo que não controla custo e venda) aparecem como "—". */
export function formatarMoeda(valor: number | null | undefined): string {
  return valor == null ? '—' : formatadorMoeda.format(valor);
}

export function formatarHoras(valor: number): string {
  return `${valor.toLocaleString('pt-BR', { maximumFractionDigits: 1 })}h`;
}

export function formatarDataCurta(dataIso: string): string {
  const [ano, mes, dia] = dataIso.split('-').map(Number);
  return formatadorData.format(new Date(ano, mes - 1, dia));
}

export function formatarData(dataIso: string | null): string {
  if (!dataIso) return 'Sem apontamentos';
  return formatadorDataCompleta.format(new Date(dataIso));
}

/** Tamanho de arquivo legível, ex.: "2,1 MB" ou "350 KB". */
export function formatarTamanhoDeArquivo(bytes: number): string {
  const umMb = 1024 * 1024;
  if (bytes < umMb) return `${Math.max(1, Math.round(bytes / 1024)).toLocaleString('pt-BR')} KB`;
  return `${(bytes / umMb).toLocaleString('pt-BR', { maximumFractionDigits: 1 })} MB`;
}
