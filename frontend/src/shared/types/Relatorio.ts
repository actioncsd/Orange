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
  /** Valores planejados só fazem sentido quando o tipo do projeto controla custo e venda (US-04C). */
  controlaCustoEVenda: boolean;
  custoComercialPlanejado: number | null;
  valorVenda: number | null;
  impostos: number | null;
  margemPlanejada: number | null;
}

export interface RelatorioParceiro {
  nomeParceiro: string;
  detalhamento: RelatorioApontamento[];
  horasTotais: number;
  custoTotal: number;
}
