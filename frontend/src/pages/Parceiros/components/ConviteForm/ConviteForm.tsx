import { useState } from 'react';
import type { FormEvent } from 'react';
import { Button } from '../../../../shared/components/Button/Button';
import { PERFIS } from '../../../../shared/types/Auth';
import type { EnviarConviteInput } from '../../../../shared/types/Convite';
import {
  FUNCOES_PARCEIRO,
  ROTULO_FUNCAO_PARCEIRO,
  ROTULO_TIPO_CONTRATO,
  TIPOS_CONTRATO,
} from '../../../../shared/types/Parceiro';
import type { FuncaoParceiro, TipoContratoParceiro } from '../../../../shared/types/Parceiro';
import type { Projeto } from '../../../../shared/types/Projeto';
import { isValidEmail } from '../../../../shared/utils/emailValidation';

interface ConviteFormProps {
  projetos: Projeto[];
  enviando?: boolean;
  onSubmit: (values: EnviarConviteInput) => Promise<void>;
  onCancelar: () => void;
}

/** Quem convida define perfil, função, contrato e custo; com projeto, também a alocação inicial. */
export function ConviteForm({ projetos, enviando = false, onSubmit, onCancelar }: ConviteFormProps) {
  const [email, setEmail] = useState('');
  const [perfil, setPerfil] = useState<EnviarConviteInput['perfil']>('Colaborador');
  const [funcao, setFuncao] = useState<FuncaoParceiro>('Desenvolvedor');
  const [tipoContrato, setTipoContrato] = useState<TipoContratoParceiro>('CltPj8Horas');
  const [custoHora, setCustoHora] = useState('');
  const [projetoId, setProjetoId] = useState('');
  const [horasPlanejadas, setHorasPlanejadas] = useState('');
  const [custoHoraEspecifico, setCustoHoraEspecifico] = useState('');
  const [erro, setErro] = useState<string | null>(null);

  async function handleSubmit(event: FormEvent) {
    event.preventDefault();

    if (!isValidEmail(email)) return setErro('Informe um e-mail válido.');
    if (custoHora === '' || Number(custoHora) < 0) return setErro('Informe o custo hora (pode ser zero).');
    if (projetoId && !(Number(horasPlanejadas) > 0)) return setErro('Informe as horas planejadas no projeto.');

    setErro(null);
    await onSubmit({
      email: email.trim(),
      perfil,
      funcao,
      tipoContrato,
      custoHora: Number(custoHora),
      projetoId: projetoId || null,
      horasPlanejadas: projetoId ? Number(horasPlanejadas) : null,
      custoHoraEspecifico: projetoId && custoHoraEspecifico !== '' ? Number(custoHoraEspecifico) : null,
    });
  }

  return (
    <form onSubmit={handleSubmit} noValidate>
      <div className="row row-cols-1 row-cols-md-2 g-3">
        <div>
          <label className="form-label" htmlFor="convite-email">E-mail</label>
          <input
            id="convite-email"
            className="form-control"
            type="email"
            value={email}
            onChange={(e) => setEmail(e.target.value)}
            placeholder="pessoa@empresa.com.br"
            required
            disabled={enviando}
          />
        </div>

        <div>
          <label className="form-label" htmlFor="convite-perfil">Perfil de acesso</label>
          <select id="convite-perfil" className="form-select" value={perfil} onChange={(e) => setPerfil(e.target.value as EnviarConviteInput['perfil'])} disabled={enviando}>
            {PERFIS.map((opcao) => <option key={opcao} value={opcao}>{opcao}</option>)}
          </select>
        </div>

        <div>
          <label className="form-label" htmlFor="convite-funcao">Função</label>
          <select id="convite-funcao" className="form-select" value={funcao} onChange={(e) => setFuncao(e.target.value as FuncaoParceiro)} disabled={enviando}>
            {FUNCOES_PARCEIRO.map((opcao) => <option key={opcao} value={opcao}>{ROTULO_FUNCAO_PARCEIRO[opcao]}</option>)}
          </select>
        </div>

        <div>
          <label className="form-label" htmlFor="convite-contrato">Tipo de contrato</label>
          <select id="convite-contrato" className="form-select" value={tipoContrato} onChange={(e) => setTipoContrato(e.target.value as TipoContratoParceiro)} disabled={enviando}>
            {TIPOS_CONTRATO.map((opcao) => <option key={opcao} value={opcao}>{ROTULO_TIPO_CONTRATO[opcao]}</option>)}
          </select>
        </div>

        <div>
          <label className="form-label" htmlFor="convite-custo">Custo hora (R$)</label>
          <input id="convite-custo" className="form-control" type="number" min="0" step="0.01" value={custoHora} onChange={(e) => setCustoHora(e.target.value)} required disabled={enviando} />
        </div>

        <div>
          <label className="form-label" htmlFor="convite-projeto">Projeto</label>
          <select id="convite-projeto" className="form-select" value={projetoId} onChange={(e) => setProjetoId(e.target.value)} disabled={enviando}>
            <option value="">Sem projeto (só a organização)</option>
            {projetos.map((projeto) => (
              <option key={projeto.id} value={projeto.id}>{projeto.codigoProjeto} - {projeto.nome}</option>
            ))}
          </select>
        </div>

        {projetoId && (
          <>
            <div>
              <label className="form-label" htmlFor="convite-horas">Horas planejadas no projeto</label>
              <input id="convite-horas" className="form-control" type="number" min="1" step="1" value={horasPlanejadas} onChange={(e) => setHorasPlanejadas(e.target.value)} required disabled={enviando} />
            </div>
            <div>
              <label className="form-label" htmlFor="convite-custo-especifico">Custo hora neste projeto (opcional)</label>
              <input id="convite-custo-especifico" className="form-control" type="number" min="0" step="0.01" value={custoHoraEspecifico} onChange={(e) => setCustoHoraEspecifico(e.target.value)} disabled={enviando} />
            </div>
          </>
        )}
      </div>

      {erro && <div className="alert alert-danger py-2 small mt-3 mb-0" role="alert">{erro}</div>}

      <div className="mt-3 d-flex gap-2">
        <Button type="submit" disabled={enviando}>{enviando ? 'Enviando...' : 'Enviar convite'}</Button>
        <Button type="button" variant="ghost" onClick={onCancelar} disabled={enviando}>Cancelar</Button>
      </div>
    </form>
  );
}
