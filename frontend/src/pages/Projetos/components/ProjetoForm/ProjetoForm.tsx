import { useState } from 'react';
import type { FormEvent } from 'react';
import { Button } from '../../../../shared/components/Button/Button';
import { TIPOS_PROJETO } from '../../../../shared/types/Projeto';
import type { CreateProjetoInput } from '../../../../shared/services/projetosService';
import type { Conta } from '../../../../shared/types/Conta';
import type { Projeto } from '../../../../shared/types/Projeto';

interface ProjetoFormProps {
  contas: Conta[];
  /** Membros ativos da organização com função de Gerente de Projetos. */
  gerentes: { id: string; nome: string }[];
  valoresIniciais?: Projeto;
  salvando?: boolean;
  onSubmit: (values: CreateProjetoInput) => void;
  onCancelar: () => void;
}

export function ProjetoForm({ contas, gerentes, valoresIniciais, salvando = false, onSubmit, onCancelar }: ProjetoFormProps) {
  const ehEdicao = !!valoresIniciais;
  const [contaId, setContaId] = useState(valoresIniciais?.contaId ?? '');
  const [codigoProjeto, setCodigoProjeto] = useState(valoresIniciais?.codigoProjeto ?? '');
  const [nome, setNome] = useState(valoresIniciais?.nome ?? '');
  const [descricao, setDescricao] = useState(valoresIniciais?.descricao ?? '');
  const [gerenteResponsavelId, setGerenteResponsavelId] = useState(valoresIniciais?.gerenteResponsavelId ?? '');
  const [tipoProjeto, setTipoProjeto] = useState<CreateProjetoInput['tipoProjeto']>(valoresIniciais?.tipoProjeto ?? 'Ams');
  const [custoComercialPlanejado, setCustoComercialPlanejado] = useState(valoresIniciais ? String(valoresIniciais.custoComercialPlanejado) : '');
  const [valorVenda, setValorVenda] = useState(valoresIniciais ? String(valoresIniciais.valorVenda) : '');

  function handleSubmit(event: FormEvent) {
    event.preventDefault();

    if (!contaId || !codigoProjeto.trim() || !nome.trim() || !gerenteResponsavelId || !custoComercialPlanejado || !valorVenda) return;

    onSubmit({
      contaId,
      codigoProjeto: codigoProjeto.trim(),
      nome: nome.trim(),
      descricao: descricao.trim(),
      gerenteResponsavelId,
      tipoProjeto,
      custoComercialPlanejado: Number(custoComercialPlanejado),
      valorVenda: Number(valorVenda),
    });

    if (!ehEdicao) {
      setCodigoProjeto('');
      setNome('');
      setDescricao('');
      setCustoComercialPlanejado('');
      setValorVenda('');
    }
  }

  return (
    <form onSubmit={handleSubmit}>
      <div className="row row-cols-1 row-cols-md-2 g-3">
        <div>
          <label className="form-label">Conta</label>
          <select className="form-select" aria-label="Conta" value={contaId} onChange={(e) => setContaId(e.target.value)} disabled={ehEdicao} required>
            <option value="">Selecione...</option>
            {contas.map((conta) => (
              <option key={conta.id} value={conta.id}>
                {conta.nome}
              </option>
            ))}
          </select>
        </div>

        <div>
          <label className="form-label">Código do Projeto</label>
          <input className="form-control" aria-label="Código do Projeto" value={codigoProjeto} onChange={(e) => setCodigoProjeto(e.target.value)} required />
        </div>

        <div>
          <label className="form-label">Nome do Projeto</label>
          <input className="form-control" aria-label="Nome do Projeto" value={nome} onChange={(e) => setNome(e.target.value)} maxLength={40} required />
        </div>

        <div>
          <label className="form-label">Descrição</label>
          <input className="form-control" aria-label="Descrição do Projeto" value={descricao} onChange={(e) => setDescricao(e.target.value)} maxLength={100} />
        </div>

        <div>
          <label className="form-label">Gerente Responsável</label>
          <select className="form-select" aria-label="Gerente Responsável" value={gerenteResponsavelId} onChange={(e) => setGerenteResponsavelId(e.target.value)} required>
            <option value="">Selecione...</option>
            {gerentes.map((gerente) => (
              <option key={gerente.id} value={gerente.id}>
                {gerente.nome}
              </option>
            ))}
          </select>
        </div>

        <div>
          <label className="form-label">Tipo de Projeto</label>
          <select className="form-select" aria-label="Tipo de Projeto" value={tipoProjeto} onChange={(e) => setTipoProjeto(e.target.value as CreateProjetoInput['tipoProjeto'])}>
            {TIPOS_PROJETO.map((tipo) => (
              <option key={tipo} value={tipo}>
                {tipo}
              </option>
            ))}
          </select>
        </div>

        <div>
          <label className="form-label">Custo Comercial Planejado</label>
          <input
            className="form-control"
            aria-label="Custo Comercial Planejado"
            type="number"
            min="0"
            step="0.01"
            value={custoComercialPlanejado}
            onChange={(e) => setCustoComercialPlanejado(e.target.value)}
            required
          />
        </div>

        <div>
          <label className="form-label">Valor de Venda</label>
          <input className="form-control" aria-label="Valor de Venda" type="number" min="0" step="0.01" value={valorVenda} onChange={(e) => setValorVenda(e.target.value)} required />
        </div>
      </div>
      <div className="mt-3 d-flex gap-2">
        <Button type="submit" disabled={salvando}>{salvando ? 'Salvando...' : ehEdicao ? 'Salvar alterações' : 'Cadastrar Projeto'}</Button>
        <Button type="button" variant="ghost" onClick={onCancelar} disabled={salvando}>Cancelar</Button>
      </div>
    </form>
  );
}
