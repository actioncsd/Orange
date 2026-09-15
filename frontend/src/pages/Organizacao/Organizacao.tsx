import { useCallback, useEffect, useMemo, useState } from 'react';
import { FiEdit2, FiPlus, FiSearch } from 'react-icons/fi';
import { organizacoesService } from '../../shared/services/organizacoesService';
import type { Organizacao as OrganizacaoType } from '../../shared/types/Organizacao';
import { Button } from '../../shared/components/Button/Button';
import { Spinner } from '../../shared/components/Spinner/Spinner';
import { useToast } from '../../shared/context/ToastContext';
import { useAuth } from '../../shared/context/AuthContext';
import { OrganizacaoForm } from './components/OrganizacaoForm/OrganizacaoForm';
import type { OrganizacaoFormValues } from './components/OrganizacaoForm/OrganizacaoForm';

export function Organizacao() {
  const { usuario } = useAuth();
  const ehAdminGeral = usuario?.perfil === 'AdminGeral';
  return ehAdminGeral ? <GridOrganizacoes /> : <GridOrganizacaoAtual />;
}

function GridOrganizacoes() {
  const { mostrarSucesso, mostrarErro } = useToast();
  const { recarregarSessao } = useAuth();
  const [organizacoes, setOrganizacoes] = useState<OrganizacaoType[]>([]);
  const [busca, setBusca] = useState('');
  const [carregando, setCarregando] = useState(true);
  const [salvando, setSalvando] = useState(false);
  const [mostrarForm, setMostrarForm] = useState(false);
  const [organizacaoEmEdicao, setOrganizacaoEmEdicao] = useState<OrganizacaoType | null>(null);

  const carregar = useCallback(async () => {
    setCarregando(true);
    try {
      setOrganizacoes(await organizacoesService.list());
    } catch {
      mostrarErro('Não foi possível carregar as organizações.');
    } finally {
      setCarregando(false);
    }
  }, [mostrarErro]);

  useEffect(() => {
    carregar();
  }, [carregar]);

  function abrirNovo() {
    setOrganizacaoEmEdicao(null);
    setMostrarForm(true);
  }

  function abrirEdicao(org: OrganizacaoType) {
    setOrganizacaoEmEdicao(org);
    setMostrarForm(true);
  }

  function fecharForm() {
    setMostrarForm(false);
    setOrganizacaoEmEdicao(null);
  }

  async function salvar(values: OrganizacaoFormValues) {
    setSalvando(true);
    try {
      if (organizacaoEmEdicao) {
        await organizacoesService.update(organizacaoEmEdicao.id, values);
        mostrarSucesso('Organização atualizada com sucesso.');
      } else {
        await organizacoesService.create(values);
        // Quem cria entra como Administrador: a nova organização passa a aparecer no seletor.
        await recarregarSessao();
        mostrarSucesso('Organização cadastrada com sucesso.');
      }
      fecharForm();
      await carregar();
    } catch {
      mostrarErro('Não foi possível salvar a organização. Verifique os dados informados.');
    } finally {
      setSalvando(false);
    }
  }

  const organizacoesFiltradas = useMemo(() => {
    const termo = busca.trim().toLowerCase();
    if (!termo) return organizacoes;
    return organizacoes.filter((org) => org.nome.toLowerCase().includes(termo) || org.cnpj.includes(termo));
  }, [organizacoes, busca]);

  if (mostrarForm) {
    return (
      <div className="card p-3 p-md-4 border-0 shadow-sm">
        <h2 className="h5 mb-3">{organizacaoEmEdicao ? 'Editar Organização' : 'Nova Organização'}</h2>
        <OrganizacaoForm valoresIniciais={organizacaoEmEdicao ?? undefined} salvando={salvando} onSubmit={salvar} onCancelar={fecharForm} />
      </div>
    );
  }

  return (
    <div className="card p-3 p-md-4 border-0 shadow-sm">
      <div className="d-flex flex-wrap align-items-end gap-2 mb-3">
        <div className="flex-grow-1" style={{ minWidth: 220 }}>
          <label className="form-label" htmlFor="filtro-busca-org">Buscar</label>
          <div className="input-group">
            <span className="input-group-text"><FiSearch aria-hidden="true" /></span>
            <input
              id="filtro-busca-org"
              className="form-control"
              aria-label="Buscar"
              placeholder="Buscar por nome ou CNPJ..."
              value={busca}
              onChange={(e) => setBusca(e.target.value)}
            />
          </div>
        </div>

        <Button type="button" onClick={abrirNovo} className="d-flex align-items-center gap-2">
          <FiPlus aria-hidden="true" /> Nova Organização
        </Button>
      </div>

      {carregando ? (
        <Spinner bloco rotulo="Carregando organizações..." />
      ) : organizacoesFiltradas.length === 0 ? (
        <p className="text-muted text-center py-4 mb-0">Nenhuma organização encontrada.</p>
      ) : (
        <div className="table-responsive">
          <table className="table table-hover align-middle mb-0">
            <thead>
              <tr>
                <th>Nome</th>
                <th>CNPJ</th>
                <th>Cidade/UF</th>
                <th>Email</th>
                <th>Telefone</th>
                <th>% Imposto</th>
                <th className="text-end">Editar</th>
              </tr>
            </thead>
            <tbody>
              {organizacoesFiltradas.map((org) => (
                <tr key={org.id}>
                  <td>{org.nome}</td>
                  <td>{org.cnpj}</td>
                  <td>{org.cidade}/{org.uf}</td>
                  <td>{org.email}</td>
                  <td>{org.telefone}</td>
                  <td>{org.percentualImposto}%</td>
                  <td className="text-end">
                    <button className="btn btn-sm btn-outline-secondary" onClick={() => abrirEdicao(org)} aria-label={`Editar ${org.nome}`}>
                      <FiEdit2 aria-hidden="true" />
                    </button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </div>
  );
}

function GridOrganizacaoAtual() {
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
              <td>{organizacao.razaoSocial}</td>
              <td>{organizacao.cidade}/{organizacao.uf}</td>
              <td>{organizacao.email}</td>
              <td>{organizacao.telefone}</td>
              <td>{organizacao.percentualImposto}%</td>
            </tr>
          </tbody>
        </table>
      </div>
    </div>
  );
}
