import { useState } from 'react';
import type { FormEvent } from 'react';
import { Button } from '../../../../shared/components/Button/Button';
import type { AdicionarNaEquipeInput, AlocacaoEquipe, MembroDisponivel } from '../../../../shared/types/Equipe';
import { ROTULO_FUNCAO_PARCEIRO } from '../../../../shared/types/Parceiro';

interface AlocacaoFormProps {
  /** Membros da organização que ainda não estão na equipe (só para uma nova alocação). */
  disponiveis?: MembroDisponivel[];
  alocacao?: AlocacaoEquipe;
  salvando?: boolean;
  onSubmit: (values: AdicionarNaEquipeInput) => void;
  onCancelar: () => void;
}

/** Aloca um membro da organização no projeto, ou ajusta horas e custo de uma alocação existente. */
export function AlocacaoForm({ disponiveis = [], alocacao, salvando = false, onSubmit, onCancelar }: AlocacaoFormProps) {
  const ehEdicao = !!alocacao;
  const [parceiroId, setParceiroId] = useState(alocacao?.parceiroId ?? '');
  const [horas, setHoras] = useState(alocacao ? String(alocacao.quantidadeHorasParceiro) : '');
  const [custoEspecifico, setCustoEspecifico] = useState(alocacao?.custoHoraParceiro != null ? String(alocacao.custoHoraParceiro) : '');
  const [erro, setErro] = useState<string | null>(null);

  function handleSubmit(event: FormEvent) {
    event.preventDefault();

    if (!parceiroId) return setErro('Selecione quem será alocado.');
    if (!(Number(horas) > 0) || !Number.isInteger(Number(horas))) return setErro('Informe as horas planejadas (número inteiro maior que zero).');
    if (custoEspecifico !== '' && Number(custoEspecifico) < 0) return setErro('O custo hora não pode ser negativo.');

    setErro(null);
    onSubmit({
      parceiroId,
      quantidadeHorasParceiro: Number(horas),
      custoHoraParceiroEspecifico: custoEspecifico === '' ? null : Number(custoEspecifico),
    });
  }

  return (
    <form onSubmit={handleSubmit} noValidate>
      <div className="row row-cols-1 row-cols-md-3 g-3">
        <div>
          {ehEdicao ? (
            <>
              <span className="form-label d-block">Pessoa</span>
              <p className="form-control-plaintext py-2 mb-0 fw-semibold">{alocacao.nome}</p>
            </>
          ) : (
            <>
              <label className="form-label" htmlFor="alocacao-membro">Pessoa</label>
              <select id="alocacao-membro" className="form-select" value={parceiroId} onChange={(e) => setParceiroId(e.target.value)} disabled={salvando}>
                <option value="">Selecione...</option>
                {disponiveis.map((membro) => (
                  <option key={membro.id} value={membro.id}>{membro.nome} ({ROTULO_FUNCAO_PARCEIRO[membro.funcao]})</option>
                ))}
              </select>
              {disponiveis.length === 0 && (
                <div className="form-text">Todos os membros ativos já estão na equipe. Para alguém de fora, envie um convite.</div>
              )}
            </>
          )}
        </div>

        <div>
          <label className="form-label" htmlFor="alocacao-horas">Horas planejadas</label>
          <input id="alocacao-horas" className="form-control" type="number" min="1" step="1" value={horas} onChange={(e) => setHoras(e.target.value)} disabled={salvando} />
        </div>

        <div>
          <label className="form-label" htmlFor="alocacao-custo">Custo hora neste projeto (opcional)</label>
          <input
            id="alocacao-custo"
            className="form-control"
            type="number"
            min="0"
            step="0.01"
            placeholder="Usa o custo hora do membro"
            value={custoEspecifico}
            onChange={(e) => setCustoEspecifico(e.target.value)}
            disabled={salvando}
          />
        </div>
      </div>

      {erro && <div className="alert alert-danger py-2 small mt-3 mb-0" role="alert">{erro}</div>}

      <div className="mt-3 d-flex gap-2">
        <Button type="submit" disabled={salvando}>{salvando ? 'Salvando...' : ehEdicao ? 'Salvar alterações' : 'Alocar no projeto'}</Button>
        <Button type="button" variant="ghost" onClick={onCancelar} disabled={salvando}>Cancelar</Button>
      </div>
    </form>
  );
}
