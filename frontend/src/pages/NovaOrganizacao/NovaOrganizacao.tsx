import { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { organizacoesService } from '../../shared/services/organizacoesService';
import { useAuth } from '../../shared/context/AuthContext';
import { useToast } from '../../shared/context/ToastContext';
import { OrganizacaoForm } from '../Organizacao/components/OrganizacaoForm/OrganizacaoForm';
import type { OrganizacaoFormValues } from '../Organizacao/components/OrganizacaoForm/OrganizacaoForm';

/** Qualquer usuário logado pode abrir outra organização; ele entra nela como Administrador. */
export function NovaOrganizacao() {
  const navigate = useNavigate();
  const { trocarOrganizacao } = useAuth();
  const { mostrarSucesso, mostrarErro } = useToast();
  const [salvando, setSalvando] = useState(false);

  async function salvar(values: OrganizacaoFormValues) {
    setSalvando(true);
    try {
      const organizacao = await organizacoesService.create(values);
      await trocarOrganizacao(organizacao.id);
      mostrarSucesso(`Organização ${organizacao.nome} criada. Você já está nela como Administrador.`);
      navigate('/organizacao', { replace: true });
    } catch {
      mostrarErro('Não foi possível criar a organização. Verifique os dados informados.');
      setSalvando(false);
    }
  }

  return (
    <div className="card p-3 p-md-4 border-0 shadow-sm">
      <h2 className="h5 mb-1">Nova organização</h2>
      <p className="text-muted small mb-3">Você será o administrador da nova organização e poderá alternar entre elas pelo seletor no topo.</p>
      <OrganizacaoForm salvando={salvando} onSubmit={salvar} onCancelar={() => navigate(-1)} />
    </div>
  );
}
