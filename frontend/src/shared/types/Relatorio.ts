export interface RelatorioApontamento {
  nomeParceiro: string;
  dataApontamento: string;
  descricaoAtividade: string;
  horasAlocadas: number;
  custoApontamento: number;
}

export interface RelatorioTotalConsultor {
  nomeParceiro: string;
  horas: number;
  custo: number;
}

export interface RelatorioProjeto {
  codigoProjeto: string;
  nomeProjeto: string;
  detalhamento: RelatorioApontamento[];
  totaisPorConsultor: RelatorioTotalConsultor[];
  horasTotais: number;
  custoTotal: number;
}

export interface RelatorioParceiro {
  nomeParceiro: string;
  detalhamento: RelatorioApontamento[];
  horasTotais: number;
  custoTotal: number;
}
