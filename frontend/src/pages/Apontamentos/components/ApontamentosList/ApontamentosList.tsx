import type { MeuApontamento } from '../../../../shared/types/MinhaArea';
import { formatarHoras } from '../../../../shared/utils/formatters';

interface ApontamentosListProps {
  apontamentos: MeuApontamento[];
}

export function ApontamentosList({ apontamentos }: ApontamentosListProps) {
  if (apontamentos.length === 0) {
    return <p className="text-muted text-center py-4 mb-0">Nenhum apontamento para esta data.</p>;
  }

  return (
    <div className="table-responsive">
      <table className="table table-hover align-middle mb-0">
        <thead>
          <tr>
            <th>Organização</th>
            <th>Projeto</th>
            <th>Atividade</th>
            <th>Horas</th>
          </tr>
        </thead>
        <tbody>
          {apontamentos.map((apontamento) => (
            <tr key={apontamento.id}>
              <td>{apontamento.organizacaoNome}</td>
              <td>{apontamento.codigoProjeto} - {apontamento.projetoNome}</td>
              <td>{apontamento.descricaoAtividade}</td>
              <td>{formatarHoras(apontamento.horasAlocadas)}</td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}
