export interface ResumoDashboard {
  horasNoPeriodo: number;
  custoNoPeriodo: number;
  projetosAtivos: number;
  parceirosAtivos: number;
}

export interface HorasPorProjeto {
  codigoProjeto: string;
  nomeProjeto: string;
  horas: number;
  custo: number;
}

export interface HorasPorDia {
  data: string;
  horas: number;
}

export interface HorasPorParceiro {
  nomeParceiro: string;
  horas: number;
  custo: number;
}

export interface Dashboard {
  resumo: ResumoDashboard;
  horasPorProjeto: HorasPorProjeto[];
  horasPorDia: HorasPorDia[];
  horasPorParceiro: HorasPorParceiro[];
}
