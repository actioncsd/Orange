export interface PlanejamentoProjeto {
  id: string;
  organizacaoId: string;
  projetoId: string;
  parceiroId: string;
  custoHoraParceiro: number | null;
  quantidadeHorasParceiro: number;
  custoParceiroProjeto: number;
  ativo: boolean;
}
