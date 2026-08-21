import type { ApontamentoProjeto } from '../../../../shared/types/Apontamento';
import type { Projeto } from '../../../../shared/types/Projeto';

interface ApontamentosListProps {
  apontamentos: ApontamentoProjeto[];
  projetos: Projeto[];
}

export function ApontamentosList({ apontamentos, projetos }: ApontamentosListProps) {
  if (apontamentos.length === 0) {
    return <p className="text-muted text-center py-4 mb-0">Nenhum apontamento para esta data.</p>;
  }

  function nomeProjeto(projetoId: string) {
    const projeto = projetos.find((p) => p.id === projetoId);
    return projeto ? `${projeto.codigoProjeto} - ${projeto.nome}` : projetoId;
  }

  return (
    <div className="table-responsive">
      <table className="table table-hover align-middle mb-0">
        <thead>
          <tr>
            <th>Projeto</th>
            <th>Atividade</th>
            <th>Horas</th>
          </tr>
        </thead>
        <tbody>
          {apontamentos.map((apontamento) => (
            <tr key={apontamento.id}>
              <td>{nomeProjeto(apontamento.projetoId)}</td>
              <td>{apontamento.descricaoAtividade}</td>
              <td>{apontamento.horasAlocadas}</td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}
