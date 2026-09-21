import { useState } from 'react';
import type { FormEvent } from 'react';
import { Button } from '../Button/Button';
import { PERFIS } from '../../types/Auth';
import type { EnviarConviteInput } from '../../types/Convite';
import type { PerfilDeOrganizacao } from '../../types/Equipe';
import {
  FUNCOES_PARCEIRO,
  ROTULO_FUNCAO_PARCEIRO,
  ROTULO_TIPO_CONTRATO,
  TIPOS_CONTRATO,
} from '../../types/Parceiro';
import type { FuncaoParceiro, TipoContratoParceiro } from '../../types/Parceiro';
import { isValidEmail } from '../../utils/emailValidation';

interface ProjetoDoConvite {
  id: string;
  codigoProjeto: string;
  nome: string;
}

/** Convite para um parceiro cadastrado sem acesso: a pessoa assume o cadastro e o histórico dele. */
export interface ParceiroLegadoDoConvite {
  id: string;
  nome: string;
  funcao: FuncaoParceiro;
  tipoContrato: TipoContratoParceiro;
  custoHora: number;
}

interface ConviteFormProps {
  projetos?: ProjetoDoConvite[];
  /** Convite feito dentro de um projeto: o projeto não pode ser trocado e as horas são obrigatórias. */
  projetoFixo?: ProjetoDoConvite;
  /** O Gestor só convida Colaboradores. */
  perfisPermitidos?: readonly PerfilDeOrganizacao[];
  parceiroLegado?: ParceiroLegadoDoConvite;
  enviando?: boolean;
  onSubmit: (values: EnviarConviteInput) => Promise<void>;
  onCancelar: () => void;
}

/** Quem convida define perfil, função, contrato e custo; com projeto, também a alocação inicial. */
export function ConviteForm({
  projetos = [], projetoFixo, perfisPermitidos = PERFIS, parceiroLegado, enviando = false, onSubmit, onCancelar,
}: ConviteFormProps) {
  const [email, setEmail] = useState('');
  const [perfil, setPerfil] = useState<PerfilDeOrganizacao>(
    perfisPermitidos.includes('Colaborador') ? 'Colaborador' : perfisPermitidos[0],
  );
  const [funcao, setFuncao] = useState<FuncaoParceiro>(parceiroLegado?.funcao ?? 'Desenvolvedor');
  const [tipoContrato, setTipoContrato] = useState<TipoContratoParceiro>(parceiroLegado?.tipoContrato ?? 'CltPj8Horas');
  const [custoHora, setCustoHora] = useState(parceiroLegado ? String(parceiroLegado.custoHora) : '');
  const [projetoSelecionado, setProjetoSelecionado] = useState('');
  const [horasPlanejadas, setHorasPlanejadas] = useState('');
  const [custoHoraEspecifico, setCustoHoraEspecifico] = useState('');
  const [erro, setErro] = useState<string | null>(null);

  const projetoId = projetoFixo?.id ?? projetoSelecionado;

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
      ...(parceiroLegado ? { parceiroExistenteId: parceiroLegado.id } : {}),
    });
  }

  return (
    <form onSubmit={handleSubmit} noValidate>
      {parceiroLegado && (
        <div className="alert alert-info py-2 small" role="note">
          Convite para <strong>{parceiroLegado.nome}</strong>: ao aceitar, a pessoa assume este cadastro e o histórico de horas.
        </div>
      )}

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
          <select
            id="convite-perfil"
            className="form-select"
            value={perfil}
            onChange={(e) => setPerfil(e.target.value as PerfilDeOrganizacao)}
            disabled={enviando || perfisPermitidos.length === 1}
          >
            {perfisPermitidos.map((opcao) => <option key={opcao} value={opcao}>{opcao}</option>)}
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

        {projetoFixo ? (
          <div>
            <span className="form-label d-block">Projeto</span>
            <p className="form-control-plaintext py-2 mb-0">{projetoFixo.codigoProjeto} - {projetoFixo.nome}</p>
          </div>
        ) : (
          <div>
            <label className="form-label" htmlFor="convite-projeto">Projeto</label>
            <select id="convite-projeto" className="form-select" value={projetoSelecionado} onChange={(e) => setProjetoSelecionado(e.target.value)} disabled={enviando}>
              <option value="">Sem projeto (só a organização)</option>
              {projetos.map((projeto) => (
                <option key={projeto.id} value={projeto.id}>{projeto.codigoProjeto} - {projeto.nome}</option>
              ))}
            </select>
          </div>
        )}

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

      {projetoId && (
        <p className="form-text mb-0 mt-2">Se o e-mail já for de alguém da organização, a pessoa é alocada direto no projeto, sem novo convite.</p>
      )}

      {erro && <div className="alert alert-danger py-2 small mt-3 mb-0" role="alert">{erro}</div>}

      <div className="mt-3 d-flex gap-2">
        <Button type="submit" disabled={enviando}>{enviando ? 'Enviando...' : 'Enviar convite'}</Button>
        <Button type="button" variant="ghost" onClick={onCancelar} disabled={enviando}>Cancelar</Button>
      </div>
    </form>
  );
}
