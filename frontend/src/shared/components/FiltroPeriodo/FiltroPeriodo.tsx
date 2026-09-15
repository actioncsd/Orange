export interface ProjetoDoFiltro {
  id: string;
  codigoProjeto: string;
  nome: string;
}

export interface ConsultorDoFiltro {
  id: string;
  nome: string;
}

export interface FiltroPeriodoValues {
  dataInicio: string;
  dataFim: string;
  projetoId: string;
  parceiroId: string;
}

interface FiltroPeriodoProps {
  valores: FiltroPeriodoValues;
  onChange: (valores: FiltroPeriodoValues) => void;
  projetos: ProjetoDoFiltro[];
  parceiros?: ConsultorDoFiltro[];
  mostrarFiltroConsultor?: boolean;
}

export function FiltroPeriodo({ valores, onChange, projetos, parceiros = [], mostrarFiltroConsultor = true }: FiltroPeriodoProps) {
  function atualizar(campo: keyof FiltroPeriodoValues, valor: string) {
    onChange({ ...valores, [campo]: valor });
  }

  return (
    <div className="d-flex flex-wrap align-items-end gap-2 mb-3">
      <div style={{ minWidth: 160 }}>
        <label className="form-label" htmlFor="filtro-data-inicio">Data inicial</label>
        <input
          id="filtro-data-inicio"
          className="form-control"
          type="date"
          value={valores.dataInicio}
          max={valores.dataFim || undefined}
          onChange={(e) => atualizar('dataInicio', e.target.value)}
        />
      </div>

      <div style={{ minWidth: 160 }}>
        <label className="form-label" htmlFor="filtro-data-fim">Data final</label>
        <input
          id="filtro-data-fim"
          className="form-control"
          type="date"
          value={valores.dataFim}
          min={valores.dataInicio || undefined}
          onChange={(e) => atualizar('dataFim', e.target.value)}
        />
      </div>

      <div className="flex-grow-1" style={{ minWidth: 200 }}>
        <label className="form-label" htmlFor="filtro-projeto">Projeto</label>
        <select
          id="filtro-projeto"
          className="form-select"
          value={valores.projetoId}
          onChange={(e) => atualizar('projetoId', e.target.value)}
        >
          <option value="">Todos os projetos</option>
          {projetos.map((projeto) => (
            <option key={projeto.id} value={projeto.id}>
              {projeto.codigoProjeto} — {projeto.nome}
            </option>
          ))}
        </select>
      </div>

      {mostrarFiltroConsultor && (
        <div className="flex-grow-1" style={{ minWidth: 200 }}>
          <label className="form-label" htmlFor="filtro-consultor">Consultor</label>
          <select
            id="filtro-consultor"
            className="form-select"
            value={valores.parceiroId}
            onChange={(e) => atualizar('parceiroId', e.target.value)}
          >
            <option value="">Todos os consultores</option>
            {parceiros.map((parceiro) => (
              <option key={parceiro.id} value={parceiro.id}>
                {parceiro.nome}
              </option>
            ))}
          </select>
        </div>
      )}
    </div>
  );
}
