const formatadorMoeda = new Intl.NumberFormat('pt-BR', { style: 'currency', currency: 'BRL' });
const formatadorData = new Intl.DateTimeFormat('pt-BR', { day: '2-digit', month: '2-digit' });
const formatadorDataCompleta = new Intl.DateTimeFormat('pt-BR', {
  day: '2-digit',
  month: '2-digit',
  year: 'numeric',
  timeZone: 'UTC',
});

export function formatarMoeda(valor: number): string {
  return formatadorMoeda.format(valor);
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