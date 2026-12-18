import type { TipoDeProjeto } from '../../../../../shared/types/Configuracao';

interface TiposProjetoListProps {
  tipos: TipoDeProjeto[];
  onEditar: (tipo: TipoDeProjeto) => void;
  onAlternarStatus: (tipo: TipoDeProjeto) => void;
  onExcluir: (tipo: TipoDeProjeto) => void;
}

export function TiposProjetoList({ tipos, onEditar, onAlternarStatus, onExcluir }: TiposProjetoListProps) {
  return (
    <div className="table-responsive">
      <table className="table table-hover align-middle mb-0">
        <thead>
          <tr>
            <th>Nome</th>
            <th>Sigla</th>
            <th>Próximo código</th>
            <th>Gerentes</th>
            <th>Situação</th>
            <th className="text-end">Ações</th>
          </tr>
        </thead>
        <tbody>
          {tipos.map((tipo) => (
            <tr key={tipo.id}>
              <td>{tipo.nome}</td>
              <td>{tipo.sigla}</td>
              <td>{tipo.proximoCodigo}</td>
              <td>
                {tipo.gerentes.map((g) => `${g.tipoGerenteNome}${g.obrigatorio ? '*' : ''}`).join(', ')}
              </td>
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
      <p className="text-muted small mt-2 mb-0">* gerente obrigatório</p>
    </div>
  );
}
