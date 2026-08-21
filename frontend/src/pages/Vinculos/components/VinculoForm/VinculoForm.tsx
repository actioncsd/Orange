import { useState } from 'react';
import type { FormEvent } from 'react';
import { Button } from '../../../../shared/components/Button/Button';
import type { Parceiro } from '../../../../shared/types/Parceiro';
import type { PlanejamentoProjeto } from '../../../../shared/types/PlanejamentoProjeto';
import type { AtualizarPlanejamentoInput, CriarPlanejamentoInput } from '../../../../shared/services/projetosService';

interface VinculoFormProps {
  parceiros: Parceiro[];
  valoresIniciais?: PlanejamentoProjeto;
  salvando?: boolean;
  onSubmit: (values: CriarPlanejamentoInput | AtualizarPlanejamentoInput) => void;
  onCancelar: () => void;
}

export function VinculoForm({ parceiros, valoresIniciais, salvando = false, onSubmit, onCancelar }: VinculoFormProps) {
  const ehEdicao = !!valoresIniciais;
  const [parceiroId, setParceiroId] = useState(valoresIniciais?.parceiroId ?? '');
  const [quantidadeHorasParceiro, setQuantidadeHorasParceiro] = useState(
    valoresIniciais ? String(valoresIniciais.quantidadeHorasParceiro) : '',
  );
  const [custoHoraParceiroEspecifico, setCustoHoraParceiroEspecifico] = useState(
    valoresIniciais?.custoHoraParceiro ? String(valoresIniciais.custoHoraParceiro) : '',
  );
  const [erro, setErro] = useState<string | null>(null);

  function handleSubmit(event: FormEvent) {
    event.preventDefault();

    if (!ehEdicao && !parceiroId) {
      setErro('Selecione o parceiro.');
      return;
    }

    const horas = Number(quantidadeHorasParceiro);
    if (!horas || horas <= 0) {
      setErro('Informe a quantidade de horas (maior que zero).');
      return;
    }

    setErro(null);

    if (ehEdicao) {
      onSubmit({
        quantidadeHorasParceiro: horas,
        custoHoraParceiroEspecifico: custoHoraParceiroEspecifico ? Number(custoHoraParceiroEspecifico) : null,
      });
      return;
    }

    onSubmit({
      parceiroId,
      quantidadeHorasParceiro: horas,
      custoHoraParceiroEspecifico: custoHoraParceiroEspecifico ? Number(custoHoraParceiroEspecifico) : null,
    });

    setParceiroId('');
    setQuantidadeHorasParceiro('');
    setCustoHoraParceiroEspecifico('');
  }

  return (
    <form onSubmit={handleSubmit}>
      <div className="row row-cols-1 row-cols-md-2 g-3">
        <div>
          <label className="form-label">Parceiro</label>
          <select
            className="form-select"
            aria-label="Parceiro"
            value={parceiroId}
            onChange={(e) => setParceiroId(e.target.value)}
            disabled={ehEdicao}
            required
          >
            <option value="">Selecione...</option>
            {parceiros.map((parceiro) => (
              <option key={parceiro.id} value={parceiro.id}>
                {parceiro.nome} — {parceiro.cpf}
              </option>
            ))}
          </select>
        </div>

        <div>
          <label className="form-label">Horas liberadas no projeto</label>
          <input
            className="form-control"
            aria-label="Quantidade de horas do parceiro"
            type="number"
            min="1"
            step="1"
            value={quantidadeHorasParceiro}
            onChange={(e) => setQuantidadeHorasParceiro(e.target.value)}
            required
          />
        </div>

        <div>
          <label className="form-label">Custo/hora específico (opcional)</label>
          <input
            className="form-control"
            aria-label="Custo por hora específico do vínculo"
            type="number"
            min="0"
            step="0.01"
            placeholder="Deixe em branco para usar o custo/hora do parceiro"
            value={custoHoraParceiroEspecifico}
            onChange={(e) => setCustoHoraParceiroEspecifico(e.target.value)}
          />
        </div>
      </div>

      {erro && <p className="alert alert-danger py-2 small mt-3 mb-0">{erro}</p>}

      <div className="mt-3 d-flex gap-2">
        <Button type="submit" disabled={salvando}>{salvando ? 'Salvando...' : ehEdicao ? 'Salvar alterações' : 'Criar Vínculo'}</Button>
        <Button type="button" variant="ghost" onClick={onCancelar} disabled={salvando}>Cancelar</Button>
      </div>
    </form>
  );
}
