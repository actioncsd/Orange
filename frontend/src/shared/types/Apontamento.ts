export interface ApontamentoProjeto {
  id: string;
  parceiroId: string;
  dataApontamento: string;
  projetoId: string;
  descricaoAtividade: string;
  horasAlocadas: number;
}

export interface ResumoHorasDia {
  horasTotais: number;
  horasContratadas: number | null;
  completo: boolean;
  mensagem: string | null;
}
