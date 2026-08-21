import { FiEdit2 } from 'react-icons/fi';
import type { PlanejamentoProjeto } from '../../../../shared/types/PlanejamentoProjeto';
import type { Parceiro } from '../../../../shared/types/Parceiro';

interface VinculosListProps {
  vinculos: PlanejamentoProjeto[];
  parceiros: Parceiro[];
  onEditar: (vinculo: PlanejamentoProjeto) => void;
  onAtivar: (vinculo: PlanejamentoProjeto) => void;
  onInativar: (vinculo: PlanejamentoProjeto) => void;
}

export function VinculosList({ vinculos, parceiros, onEditar, onAtivar, onInativar }: VinculosListProps) {
  if (vinculos.length === 0) {
    return <p className="text-muted text-center py-4 mb-0">Nenhum vínculo cadastrado para este projeto.</p>;
  }

  function nomeParceiro(parceiroId: string) {
    return parceiros.find((p) => p.id === parceiroId)?.nome ?? parceiroId;
  }

  return (
    <div className="table-responsive">
      <table className="table table-hover align-middle mb-0">
        <thead>
          <tr>
            <th>Parceiro</th>
            <th>Horas liberadas</th>
            <th>Custo/hora</th>
            <th>Status</th>
            <th className="text-end">Editar</th>
          </tr>
        </thead>
        <tbody>
          {vinculos.map((vinculo) => (
            <tr key={vinculo.id}>
              <td>{nomeParceiro(vinculo.parceiroId)}</td>
              <td>{vinculo.quantidadeHorasParceiro}h</td>
              <td>{vinculo.custoHoraParceiro !== null ? `R$ ${vinculo.custoHoraParceiro.toFixed(2)}` : 'Custo do parceiro'}</td>
              <td>
                <div className="form-check form-switch mb-0">
                  <input
                    className="form-check-input"
                    type="checkbox"
                    role="switch"
                    checked={vinculo.ativo}
                    onChange={() => (vinculo.ativo ? onInativar(vinculo) : onAtivar(vinculo))}
                    aria-label={vinculo.ativo ? `Inativar vínculo com ${nomeParceiro(vinculo.parceiroId)}` : `Ativar vínculo com ${nomeParceiro(vinculo.parceiroId)}`}
                  />
                  <label className="form-check-label small">{vinculo.ativo ? 'Ativo' : 'Inativo'}</label>
                </div>
              </td>
              <td className="text-end">
                <button
                  className="btn btn-sm btn-outline-secondary"
                  onClick={() => onEditar(vinculo)}
                  aria-label={`Editar vínculo com ${nomeParceiro(vinculo.parceiroId)}`}
                >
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
