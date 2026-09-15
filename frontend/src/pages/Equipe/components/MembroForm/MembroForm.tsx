import { useState } from 'react';
import type { FormEvent } from 'react';
import { Button } from '../../../../shared/components/Button/Button';
import { PERFIS } from '../../../../shared/types/Auth';
import type { AtualizarMembroInput, MembroEquipe, PerfilDeOrganizacao } from '../../../../shared/types/Equipe';
import { FUNCOES_PARCEIRO, ROTULO_FUNCAO_PARCEIRO, ROTULO_TIPO_CONTRATO, TIPOS_CONTRATO } from '../../../../shared/types/Parceiro';
import type { FuncaoParceiro, TipoContratoParceiro } from '../../../../shared/types/Parceiro';

interface MembroFormProps {
  membro: MembroEquipe;
  salvando?: boolean;
  onSubmit: (values: AtualizarMembroInput) => void;
  onCancelar: () => void;
}

/** Condições do membro nesta organização. Nome e e-mail são da conta da pessoa e não mudam aqui. */
export function MembroForm({ membro, salvando = false, onSubmit, onCancelar }: MembroFormProps) {
  const [perfil, setPerfil] = useState<PerfilDeOrganizacao>(membro.perfil);
  const [funcao, setFuncao] = useState<FuncaoParceiro>(membro.funcao);
  const [tipoContrato, setTipoContrato] = useState<TipoContratoParceiro>(membro.tipoContrato);
  const [custoHora, setCustoHora] = useState(String(membro.custoHora));
  const [erro, setErro] = useState<string | null>(null);

  function handleSubmit(event: FormEvent) {
    event.preventDefault();

    if (custoHora === '' || Number(custoHora) < 0) {
      setErro('Informe o custo hora (pode ser zero).');
      return;
    }

    setErro(null);
    onSubmit({ perfil, funcao, tipoContrato, custoHora: Number(custoHora) });
  }

  return (
    <form onSubmit={handleSubmit} noValidate>
      <div className="mb-3">
        <div className="fw-semibold">{membro.nome}</div>
        <div className="small text-muted">{membro.possuiAcesso ? membro.email : 'Sem acesso: envie um convite para esta pessoa entrar.'}</div>
      </div>

      <div className="row row-cols-1 row-cols-md-2 g-3">
        <div>
          <label className="form-label" htmlFor="membro-perfil">Perfil de acesso</label>
          <select id="membro-perfil" className="form-select" value={perfil} onChange={(e) => setPerfil(e.target.value as PerfilDeOrganizacao)} disabled={salvando}>
            {PERFIS.map((opcao) => <option key={opcao} value={opcao}>{opcao}</option>)}
          </select>
        </div>

        <div>
          <label className="form-label" htmlFor="membro-funcao">Função</label>
          <select id="membro-funcao" className="form-select" value={funcao} onChange={(e) => setFuncao(e.target.value as FuncaoParceiro)} disabled={salvando}>
            {FUNCOES_PARCEIRO.map((opcao) => <option key={opcao} value={opcao}>{ROTULO_FUNCAO_PARCEIRO[opcao]}</option>)}
          </select>
        </div>

        <div>
          <label className="form-label" htmlFor="membro-contrato">Tipo de contrato</label>
          <select id="membro-contrato" className="form-select" value={tipoContrato} onChange={(e) => setTipoContrato(e.target.value as TipoContratoParceiro)} disabled={salvando}>
            {TIPOS_CONTRATO.map((opcao) => <option key={opcao} value={opcao}>{ROTULO_TIPO_CONTRATO[opcao]}</option>)}
          </select>
        </div>

        <div>
          <label className="form-label" htmlFor="membro-custo">Custo hora (R$)</label>
          <input id="membro-custo" className="form-control" type="number" min="0" step="0.01" value={custoHora} onChange={(e) => setCustoHora(e.target.value)} disabled={salvando} />
        </div>
      </div>

      {perfil !== membro.perfil && membro.possuiAcesso && (
        <p className="form-text mb-0 mt-2">Ao mudar o perfil, a pessoa precisa entrar de novo nesta organização para usar as novas permissões.</p>
      )}

      {erro && <div className="alert alert-danger py-2 small mt-3 mb-0" role="alert">{erro}</div>}

      <div className="mt-3 d-flex gap-2">
        <Button type="submit" disabled={salvando}>{salvando ? 'Salvando...' : 'Salvar alterações'}</Button>
        <Button type="button" variant="ghost" onClick={onCancelar} disabled={salvando}>Cancelar</Button>
      </div>
    </form>
  );
}
