import { Link } from 'react-router-dom';
import { FiEdit2, FiUsers } from 'react-icons/fi';
import type { Projeto } from '../../../../shared/types/Projeto';
import { formatarMoeda } from '../../../../shared/utils/formatters';

interface ProjetosListProps {
  projetos: Projeto[];
  /** Administrador edita e ativa/inativa; o Gestor só abre o projeto para gerenciar a equipe. */
  podeEditarCadastro?: boolean;
  onEditar?: (projeto: Projeto) => void;
  onAlternarStatus?: (projeto: Projeto) => void;
}

export function ProjetosList({ projetos, podeEditarCadastro = false, onEditar, onAlternarStatus }: ProjetosListProps) {
  if (projetos.length === 0) {
    return <p className="text-muted text-center py-4 mb-0">Nenhum projeto encontrado.</p>;
  }

  // Colunas de valores só interessam quando algum projeto listado é de um tipo que controla custo e venda (US-04C).
  const exibirValores = projetos.some((projeto) => projeto.controlaCustoEVenda);

  return (
    <div className="table-responsive">
      <table className="table table-hover align-middle mb-0">
        <thead>
          <tr>
            <th>Código</th>
            <th>Nome</th>
            {exibirValores && <th>Valor de Venda</th>}
            {exibirValores && <th>Margem Planejada</th>}
            <th>Status</th>
            <th className="text-end">Ações</th>
          </tr>
        </thead>
        <tbody>
          {projetos.map((projeto) => (
            <tr key={projeto.id}>
              <td>{projeto.codigoProjeto}</td>
              <td>
                <Link to={`/projetos/${projeto.id}`} className="text-decoration-none">{projeto.nome}</Link>
              </td>
              {exibirValores && <td>{formatarMoeda(projeto.valorVenda)}</td>}
              {exibirValores && <td>{formatarMoeda(projeto.margemPlanejada)}</td>}
              <td>
                {podeEditarCadastro && onAlternarStatus ? (
                  <div className="form-check form-switch mb-0">
                    <input
                      className="form-check-input"
                      type="checkbox"
                      role="switch"
                      checked={projeto.ativo}
                      onChange={() => onAlternarStatus(projeto)}
                      aria-label={projeto.ativo ? `Inativar ${projeto.nome}` : `Ativar ${projeto.nome}`}
                    />
                    <label className="form-check-label small">{projeto.ativo ? 'Ativo' : 'Inativo'}</label>
                  </div>
                ) : (
                  <span className={`badge ${projeto.ativo ? 'text-bg-success' : 'text-bg-secondary'}`}>{projeto.ativo ? 'Ativo' : 'Inativo'}</span>
                )}
              </td>
              <td className="text-end text-nowrap">
                <Link
                  to={`/projetos/${projeto.id}`}
                  className="btn btn-sm btn-outline-primary me-1"
                  aria-label={`Equipe de ${projeto.nome}`}
                  title="Equipe do projeto"
                >
                  <FiUsers aria-hidden="true" />
                </Link>
                {podeEditarCadastro && onEditar && (
                  <button type="button" className="btn btn-sm btn-outline-secondary" onClick={() => onEditar(projeto)} aria-label={`Editar ${projeto.nome}`}>
                    <FiEdit2 aria-hidden="true" />
                  </button>
                )}
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}
