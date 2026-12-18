import type { TipoGerente } from '../../../../../shared/types/Configuracao';

interface TiposGerenteListProps {
  tipos: TipoGerente[];
  onEditar: (tipo: TipoGerente) => void;
  onAlternarStatus: (tipo: TipoGerente) => void;
  onExcluir: (tipo: TipoGerente) => void;
}

export function TiposGerenteList({ tipos, onEditar, onAlternarStatus, onExcluir }: TiposGerenteListProps) {
  return (
    <div className="table-responsive">
      <table className="table table-hover align-middle mb-0">
        <thead>
          <tr>
            <th>Nome</th>
            <th>Situação</th>
            <th className="text-end">Ações</th>
          </tr>
        </thead>
        <tbody>
          {tipos.map((tipo) => (
            <tr key={tipo.id}>
              <td>{tipo.nome}</td>
              <td>
                <span className={`badge ${tipo.ativo ? 'text-bg-success' : 'text-bg-secondary'}`}>{tipo.ativo ? 'Ativo' : 'Inativo'}</span>
              </td>
              <td className="text-end text-nowrap">
                <button type="button" className="btn btn-sm btn-outline-secondary me-1" onClick={() => onEditar(tipo)} aria-label={`Editar ${tipo.nome}`}>
                  Editar
                </button>
                <button type="button" className="btn btn-sm btn-outline-secondary me-1" onClick={() => onAlternarStatus(tipo)} aria-label={`${tipo.ativo ? 'Inativar' : 'Ativar'} ${tipo.nome}`}>
                  {tipo.ativo ? 'Inativar' : 'Ativar'}
                </button>
                <button type="button" className="btn btn-sm btn-outline-danger" onClick={() => onExcluir(tipo)} aria-label={`Excluir ${tipo.nome}`}>
                  Excluir
                </button>
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}
