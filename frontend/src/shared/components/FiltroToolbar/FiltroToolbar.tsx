import { FiPlus, FiSearch } from 'react-icons/fi';
import { Button } from '../Button/Button';

export type FiltroStatus = 'ativos' | 'inativos' | 'todos';

interface FiltroToolbarProps {
  busca: string;
  onBuscaChange: (valor: string) => void;
  status: FiltroStatus;
  onStatusChange: (valor: FiltroStatus) => void;
  /** Sem ação principal (ex.: perfil que só consulta), o botão não aparece. */
  onNovo?: () => void;
  novoLabel?: string;
  buscaPlaceholder?: string;
  rotulosStatus?: Record<FiltroStatus, string>;
}

const ROTULOS_PADRAO: Record<FiltroStatus, string> = { ativos: 'Ativos', inativos: 'Inativos', todos: 'Todos' };

export function FiltroToolbar({
  busca, onBuscaChange, status, onStatusChange, onNovo, novoLabel, buscaPlaceholder = 'Buscar...', rotulosStatus = ROTULOS_PADRAO,
}: FiltroToolbarProps) {
  return (
    <div className="d-flex flex-wrap align-items-end gap-2 mb-3">
      <div className="flex-grow-1" style={{ minWidth: 220 }}>
        <label className="form-label" htmlFor="filtro-busca">Buscar</label>
        <div className="input-group">
          <span className="input-group-text"><FiSearch aria-hidden="true" /></span>
          <input
            id="filtro-busca"
            className="form-control"
            aria-label="Buscar"
            placeholder={buscaPlaceholder}
            value={busca}
            onChange={(e) => onBuscaChange(e.target.value)}
          />
        </div>
      </div>

      <div style={{ minWidth: 160 }}>
        <label className="form-label" htmlFor="filtro-status">Status</label>
        <select
          id="filtro-status"
          className="form-select"
          aria-label="Status"
          value={status}
          onChange={(e) => onStatusChange(e.target.value as FiltroStatus)}
        >
          <option value="ativos">{rotulosStatus.ativos}</option>
          <option value="inativos">{rotulosStatus.inativos}</option>
          <option value="todos">{rotulosStatus.todos}</option>
        </select>
      </div>

      {onNovo && (
        <Button type="button" onClick={onNovo} className="d-flex align-items-center gap-2">
          <FiPlus aria-hidden="true" /> {novoLabel}
        </Button>
      )}
    </div>
  );
}
