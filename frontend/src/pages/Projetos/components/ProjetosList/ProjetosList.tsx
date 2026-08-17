import { FiEdit2 } from 'react-icons/fi';
import type { Projeto } from '../../../../shared/types/Projeto';
import { formatarMoeda } from '../../../../shared/utils/formatters';

interface ProjetosListProps {
  projetos: Projeto[];
  organizacoes?: Record<string, string>;
  onEditar: (projeto: Projeto) => void;
  onAtivar: (projeto: Projeto) => void;
  onInativar: (projeto: Projeto) => void;
}

export function ProjetosList({ projetos, organizacoes, onEditar, onAtivar, onInativar }: ProjetosListProps) {
  if (projetos.length === 0) {
    return <p className="text-muted text-center py-4 mb-0">Nenhum projeto encontrado.</p>;
  }

  return (
    <div className="table-responsive">
      <table className="table table-hover align-middle mb-0">
        <thead>
          <tr>
            {organizacoes && <th>Organização</th>}
            <th>Código</th>
            <th>Nome</th>
            <th>Valor de Venda</th>
            <th>Margem Planejada</th>
            <th>Status</th>
            <th className="text-end">Editar</th>
          </tr>
        </thead>
        <tbody>
          {projetos.map((projeto) => (
            <tr key={projeto.id}>
              {organizacoes && <td>{organizacoes[projeto.organizacaoId] ?? '—'}</td>}
              <td>{projeto.codigoProjeto}</td>
              <td>{projeto.nome}</td>
              <td>{formatarMoeda(projeto.valorVenda)}</td>
              <td>{formatarMoeda(projeto.margemPlanejada)}</td>
              <td>
                <div className="form-check form-switch mb-0">
                  <input
                    className="form-check-input"
                    type="checkbox"
                    role="switch"
                    checked={projeto.ativo}
                    onChange={() => (projeto.ativo ? onInativar(projeto) : onAtivar(projeto))}
                    aria-label={projeto.ativo ? `Inativar ${projeto.nome}` : `Ativar ${projeto.nome}`}
                  />
                  <label className="form-check-label small">{projeto.ativo ? 'Ativo' : 'Inativo'}</label>
                </div>
              </td>
              <td className="text-end">
                <button className="btn btn-sm btn-outline-secondary" onClick={() => onEditar(projeto)} aria-label={`Editar ${projeto.nome}`}>
                  <FiEdit2 aria-hidden="true" />
                </button>
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}
