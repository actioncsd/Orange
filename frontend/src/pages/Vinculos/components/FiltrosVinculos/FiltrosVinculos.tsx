import { FiSearch } from 'react-icons/fi';
import type { FiltroStatus } from '../../../../shared/components/FiltroToolbar/FiltroToolbar';
import type { OpcoesDeVinculos } from '../../../../shared/services/vinculosService';
import type { VisaoDosVinculos } from '../../../../shared/types/Vinculo';

export interface FiltrosDaMatriz {
  busca: string;
  projetoId: string;
  parceiroId: string;
  tipoDeProjetoId: string;
  situacao: FiltroStatus;
}

interface FiltrosVinculosProps {
  filtros: FiltrosDaMatriz;
  onFiltrosChange: (alteracao: Partial<FiltrosDaMatriz>) => void;
  visao: VisaoDosVinculos;
  onVisaoChange: (visao: VisaoDosVinculos) => void;
  opcoes: OpcoesDeVinculos;
}

const VISOES: { valor: VisaoDosVinculos; rotulo: string }[] = [
  { valor: 'PorColaborador', rotulo: 'Por colaborador' },
  { valor: 'PorProjeto', rotulo: 'Por projeto' },
];

export function FiltrosVinculos({ filtros, onFiltrosChange, visao, onVisaoChange, opcoes }: FiltrosVinculosProps) {
  const tipos = [...new Map(opcoes.projetos.map((projeto) => [projeto.tipoDeProjetoId, projeto.tipoProjeto]))]
    .sort(([, a], [, b]) => a.localeCompare(b, 'pt-BR'));

  return (
    <div className="d-flex flex-column gap-3 mb-3">
      <div className="d-flex flex-wrap align-items-end gap-2">
        <div className="flex-grow-1" style={{ minWidth: 220 }}>
          <label className="form-label" htmlFor="vinculos-busca">Buscar colaborador</label>
          <div className="input-group">
            <span className="input-group-text"><FiSearch aria-hidden="true" /></span>
            <input
              id="vinculos-busca"
              className="form-control"
              placeholder="Nome do colaborador..."
              value={filtros.busca}
              onChange={(e) => onFiltrosChange({ busca: e.target.value })}
            />
          </div>
        </div>

        <div className="btn-group" role="group" aria-label="Visão da matriz">
          {VISOES.map(({ valor, rotulo }) => (
            <button
              key={valor}
              type="button"
              className={`btn ${visao === valor ? 'btn-primary' : 'btn-outline-secondary'}`}
              aria-pressed={visao === valor}
              onClick={() => onVisaoChange(valor)}
            >
              {rotulo}
            </button>
          ))}
        </div>
      </div>

      <div className="row row-cols-1 row-cols-sm-2 row-cols-xl-4 g-2">
        <div>
          <label className="form-label" htmlFor="vinculos-projeto">Projeto</label>
          <select id="vinculos-projeto" className="form-select" value={filtros.projetoId} onChange={(e) => onFiltrosChange({ projetoId: e.target.value })}>
            <option value="">Todos</option>
            {opcoes.projetos.map((projeto) => <option key={projeto.id} value={projeto.id}>{projeto.codigoProjeto} · {projeto.nome}</option>)}
          </select>
        </div>
        <div>
          <label className="form-label" htmlFor="vinculos-colaborador">Colaborador</label>
          <select id="vinculos-colaborador" className="form-select" value={filtros.parceiroId} onChange={(e) => onFiltrosChange({ parceiroId: e.target.value })}>
            <option value="">Todos</option>
            {opcoes.colaboradores.map((colaborador) => <option key={colaborador.id} value={colaborador.id}>{colaborador.nome}</option>)}
          </select>
        </div>
        <div>
          <label className="form-label" htmlFor="vinculos-tipo">Tipo de projeto</label>
          <select id="vinculos-tipo" className="form-select" value={filtros.tipoDeProjetoId} onChange={(e) => onFiltrosChange({ tipoDeProjetoId: e.target.value })}>
            <option value="">Todos</option>
            {tipos.map(([id, nome]) => <option key={id} value={id}>{nome}</option>)}
          </select>
        </div>
        <div>
          <label className="form-label" htmlFor="vinculos-situacao">Situação do vínculo</label>
          <select id="vinculos-situacao" className="form-select" value={filtros.situacao} onChange={(e) => onFiltrosChange({ situacao: e.target.value as FiltroStatus })}>
            <option value="todos">Todas</option>
            <option value="ativos">Ativos</option>
            <option value="inativos">Inativos</option>
          </select>
        </div>
      </div>
    </div>
  );
}
