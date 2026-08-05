const formatadorMoeda = new Intl.NumberFormat('pt-BR', { style: 'currency', currency: 'BRL' });
const formatadorData = new Intl.DateTimeFormat('pt-BR', { day: '2-digit', month: '2-digit' });

export function formatarMoeda(valor: number): string {
  return formatadorMoeda.format(valor);
}

export function formatarHoras(valor: number): string {
  return `${valor.toLocaleString('pt-BR', { maximumFractionDigits: 1 })}h`;
}

/** Recebe uma data ISO (yyyy-MM-dd) e devolve dd/MM — usada nos eixos dos gráficos. */
export function formatarDataCurta(dataIso: string): string {
  const [ano, mes, dia] = dataIso.split('-').map(Number);
  return formatadorData.format(new Date(ano, mes - 1, dia));
}
