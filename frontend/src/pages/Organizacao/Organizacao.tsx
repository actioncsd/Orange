import { useCallback, useEffect, useState } from 'react';
import { FiEdit2 } from 'react-icons/fi';
import { organizacoesService } from '../../shared/services/organizacoesService';
import type { Organizacao as OrganizacaoType } from '../../shared/types/Organizacao';
import { Spinner } from '../../shared/components/Spinner/Spinner';
import { useToast } from '../../shared/context/ToastContext';
import { OrganizacaoForm } from './components/OrganizacaoForm/OrganizacaoForm';
import type { OrganizacaoFormValues } from './components/OrganizacaoForm/OrganizacaoForm';

/** Organizações criadas pelo cadastro simples começam sem endereço e contato; mostra um traço até serem completados. */
function ouTraco(valor: string | null | undefined): string {
  return valor?.trim() ? valor : '—';
}

/** Dados da organização ativa. A lista de todas as organizações fica no backoffice da plataforma. */
export function Organizacao() {
  const { mostrarSucesso, mostrarErro } = useToast();
  const [organizacao, setOrganizacao] = useState<OrganizacaoType | null>(null);
  const [carregando, setCarregando] = useState(true);
  const [salvando, setSalvando] = useState(false);
  const [editando, setEditando] = useState(false);

  const carregar = useCallback(async () => {
    setCarregando(true);
    try {
      setOrganizacao(await organizacoesService.obterAtual());
    } catch {
      mostrarErro('Não foi possível carregar os dados da organização.');
    } finally {
      setCarregando(false);
    }
  }, [mostrarErro]);

  useEffect(() => {
    carregar();
  }, [carregar]);

  async function salvar(values: OrganizacaoFormValues) {
    if (!organizacao) return;
    setSalvando(true);
    try {
      await organizacoesService.update(organizacao.id, values);
      mostrarSucesso('Organização atualizada com sucesso.');
      setEditando(false);
      await carregar();
    } catch {
      mostrarErro('Não foi possível salvar a organização. Verifique os dados informados.');
    } finally {
      setSalvando(false);
    }
  }

  if (carregando) return <Spinner bloco rotulo="Carregando organização..." />;

  if (!organizacao) {
    return <p className="text-muted text-center py-5 mb-0">Dados da organização indisponíveis.</p>;
  }

  if (editando) {
    return (
      <div className="card p-3 p-md-4 border-0 shadow-sm">
        <h2 className="h5 mb-3">Editar Organização</h2>
        <OrganizacaoForm valoresIniciais={organizacao} salvando={salvando} onSubmit={salvar} onCancelar={() => setEditando(false)} />
      </div>
    );
  }

  return (
    <div className="card p-3 p-md-4 border-0 shadow-sm">
      <div className="d-flex justify-content-between align-items-start mb-3">
        <h2 className="h5 mb-0">Organização</h2>
        <button className="btn btn-sm btn-outline-secondary" onClick={() => setEditando(true)} aria-label={`Editar ${organizacao.nome}`}>
          <FiEdit2 aria-hidden="true" />
        </button>
      </div>
      <div className="table-responsive">
        <table className="table table-hover align-middle mb-0">
          <thead>
            <tr>
              <th>Nome</th>
              <th>CNPJ</th>
              <th>Razão Social</th>
              <th>Cidade/UF</th>
              <th>Email</th>
              <th>Telefone</th>
              <th>% Imposto</th>
            </tr>
          </thead>
          <tbody>
            <tr>
              <td>{organizacao.nome}</td>
              <td>{organizacao.cnpj}</td>
              <td>{ouTraco(organizacao.razaoSocial)}</td>
              <td>{ouTraco([organizacao.cidade, organizacao.uf].filter(Boolean).join('/'))}</td>
              <td>{ouTraco(organizacao.email)}</td>
              <td>{ouTraco(organizacao.telefone)}</td>
              <td>{organizacao.percentualImposto}%</td>
            </tr>
          </tbody>
        </table>
      </div>
    </div>
  );
}
