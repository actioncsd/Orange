import { useState } from 'react';
import type { FormEvent } from 'react';
import { Button } from '../../../../shared/components/Button/Button';
import { FUNCOES_PARCEIRO, ROTULO_FUNCAO_PARCEIRO, ROTULO_TIPO_CONTRATO, TIPOS_CONTRATO } from '../../../../shared/types/Parceiro';
import type { CreateParceiroInput } from '../../../../shared/services/parceirosService';
import type { Parceiro } from '../../../../shared/types/Parceiro';
import { cpfErrorMessage, maskCpf } from '../../../../shared/utils/cpf';

export type ParceiroFormValues = Omit<CreateParceiroInput, 'organizacaoId'>;

interface ParceiroFormProps {
  valoresIniciais?: Parceiro;
  salvando?: boolean;
  onSubmit: (values: ParceiroFormValues) => void;
  onCancelar: () => void;
}

export function ParceiroForm({ valoresIniciais, salvando = false, onSubmit, onCancelar }: ParceiroFormProps) {
  const ehEdicao = !!valoresIniciais;
  const [nome, setNome] = useState(valoresIniciais?.nome ?? '');
  const [cpf, setCpf] = useState(valoresIniciais?.cpf ?? '');
  const [tipoContrato, setTipoContrato] = useState<ParceiroFormValues['tipoContrato']>(valoresIniciais?.tipoContrato ?? 'CltPj8Horas');
  const [funcao, setFuncao] = useState<ParceiroFormValues['funcao']>(valoresIniciais?.funcao ?? 'Desenvolvedor');
  const [custoHora, setCustoHora] = useState(valoresIniciais ? String(valoresIniciais.custoHora) : '');
  const [erro, setErro] = useState<string | null>(null);

  function handleSubmit(event: FormEvent) {
    event.preventDefault();

    if (!nome.trim() || !custoHora) return;

    if (!ehEdicao) {
      const erroCpf = cpfErrorMessage(cpf);
      if (erroCpf) {
        setErro(erroCpf);
        return;
      }
    }

    setErro(null);
    onSubmit({ nome: nome.trim(), cpf: cpf.trim(), tipoContrato, funcao, custoHora: Number(custoHora) });

    if (!ehEdicao) {
      setNome('');
      setCpf('');
      setCustoHora('');
    }
  }

  return (
    <form onSubmit={handleSubmit}>
      <div className="row row-cols-1 row-cols-md-2 g-3">
        <div>
          <label className="form-label">Nome</label>
          <input className="form-control" aria-label="Nome do parceiro" value={nome} onChange={(e) => setNome(e.target.value)} required />
        </div>

        <div>
          <label className="form-label">CPF</label>
          <input
            className="form-control"
            aria-label="CPF"
            value={cpf}
            onChange={(e) => setCpf(maskCpf(e.target.value))}
            maxLength={14}
            placeholder="000.000.000-00"
            disabled={ehEdicao}
            required
          />
        </div>

        <div>
          <label className="form-label">Tipo de contrato</label>
          <select className="form-select" aria-label="Tipo de contrato" value={tipoContrato} onChange={(e) => setTipoContrato(e.target.value as ParceiroFormValues['tipoContrato'])}>
            {TIPOS_CONTRATO.map((tipo) => (
              <option key={tipo} value={tipo}>
                {ROTULO_TIPO_CONTRATO[tipo]}
              </option>
            ))}
          </select>
        </div>

        <div>
          <label className="form-label">Função</label>
          <select className="form-select" aria-label="Função" value={funcao} onChange={(e) => setFuncao(e.target.value as ParceiroFormValues['funcao'])}>
            {FUNCOES_PARCEIRO.map((f) => (
              <option key={f} value={f}>
                {ROTULO_FUNCAO_PARCEIRO[f]}
              </option>
            ))}
          </select>
        </div>

        <div>
          <label className="form-label">Custo hora</label>
          <input className="form-control" aria-label="Custo hora" type="number" min="0" step="0.01" value={custoHora} onChange={(e) => setCustoHora(e.target.value)} required />
        </div>
      </div>

      {erro && <p className="alert alert-danger py-2 small mt-3 mb-0">{erro}</p>}

      <div className="mt-3 d-flex gap-2">
        <Button type="submit" disabled={salvando}>{salvando ? 'Salvando...' : ehEdicao ? 'Salvar alterações' : 'Cadastrar Parceiro'}</Button>
        <Button type="button" variant="ghost" onClick={onCancelar} disabled={salvando}>Cancelar</Button>
      </div>
    </form>
  );
}
