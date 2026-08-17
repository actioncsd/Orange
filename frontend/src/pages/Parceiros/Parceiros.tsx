import { useCallback, useEffect, useState } from 'react';
import { ParceiroForm } from './components/ParceiroForm/ParceiroForm';
import type { ParceiroFormValues } from './components/ParceiroForm/ParceiroForm';
import { ParceirosList } from './components/ParceirosList/ParceirosList';
import { parceirosService } from '../../shared/services/parceirosService';
import { organizacoesService } from '../../shared/services/organizacoesService';
import type { Parceiro } from '../../shared/types/Parceiro';
import { FiltroToolbar } from '../../shared/components/FiltroToolbar/FiltroToolbar';
import type { FiltroStatus } from '../../shared/components/FiltroToolbar/FiltroToolbar';
import { ConfirmDialog } from '../../shared/components/ConfirmDialog/ConfirmDialog';
import { Spinner } from '../../shared/components/Spinner/Spinner';
import { statusParaAtivo } from '../../shared/utils/filtroStatus';
import { useDebouncedValue } from '../../shared/hooks/useDebouncedValue';
import { useToast } from '../../shared/context/ToastContext';
import { useAuth } from '../../shared/context/AuthContext';

export function Parceiros() {
  const { usuario } = useAuth();
  const ehAdminGeral = usuario?.perfil === 'AdminGeral';
  const { mostrarSucesso, mostrarErro } = useToast();
  const [parceiros, setParceiros] = useState<Parceiro[]>([]);
  const [organizacoes, setOrganizacoes] = useState<Record<string, string> | undefined>(undefined);
  const [busca, setBusca] = useState('');
  const [status, setStatus] = useState<FiltroStatus>('ativos');
  const buscaDebounced = useDebouncedValue(busca);

  const [carregando, setCarregando] = useState(true);
  const [salvando, setSalvando] = useState(false);
  const [mostrarForm, setMostrarForm] = useState(false);
  const [parceiroEmEdicao, setParceiroEmEdicao] = useState<Parceiro | null>(null);
  const [parceiroParaAlternar, setParceiroParaAlternar] = useState<Parceiro | null>(null);

  const carregar = useCallback(async () => {
    setCarregando(true);
    try {
      setParceiros(await parceirosService.search({ busca: buscaDebounced || undefined, ativo: statusParaAtivo(status) }));
    } catch {
      mostrarErro('Não foi possível carregar os parceiros.');
    } finally {
      setCarregando(false);
    }
  }, [buscaDebounced, status, mostrarErro]);

  useEffect(() => {
    carregar();
  }, [carregar]);

  useEffect(() => {
    if (!ehAdminGeral) return;
    organizacoesService.list()
      .then((lista) => setOrganizacoes(Object.fromEntries(lista.map((org) => [org.id, org.nome]))))
      .catch(() => setOrganizacoes({}));
  }, [ehAdminGeral]);

  function abrirNovo() {
    setParceiroEmEdicao(null);
    setMostrarForm(true);
  }

  function abrirEdicao(parceiro: Parceiro) {
    setParceiroEmEdicao(parceiro);
    setMostrarForm(true);
  }

  function fecharForm() {
    setMostrarForm(false);
    setParceiroEmEdicao(null);
  }

  async function salvar(values: ParceiroFormValues) {
    setSalvando(true);
    try {
      if (parceiroEmEdicao) {
        await parceirosService.update(parceiroEmEdicao.id, values);
        mostrarSucesso('Parceiro atualizado com sucesso.');
      } else {
        await parceirosService.create(values);
        mostrarSucesso('Parceiro cadastrado com sucesso.');
      }
      fecharForm();
      await carregar();
    } catch {
      mostrarErro('Não foi possível salvar o parceiro. Verifique os dados informados.');
    } finally {
      setSalvando(false);
    }
  }

  async function confirmarAlternarStatus() {
    if (!parceiroParaAlternar) return;

    setSalvando(true);
    try {
      if (parceiroParaAlternar.ativo) {
        await parceirosService.inativar(parceiroParaAlternar.id);
        mostrarSucesso('Parceiro inativado.');
      } else {
        await parceirosService.ativar(parceiroParaAlternar.id);
        mostrarSucesso('Parceiro ativado.');
      }
      setParceiroParaAlternar(null);
      await carregar();
    } catch {
      mostrarErro('Não foi possível alterar o status do parceiro.');
    } finally {
      setSalvando(false);
    }
  }

  if (mostrarForm) {
    return (
      <div className="card p-3 p-md-4 border-0 shadow-sm">
        <h2 className="h5 mb-3">{parceiroEmEdicao ? 'Editar Parceiro' : 'Novo Parceiro'}</h2>
        <ParceiroForm valoresIniciais={parceiroEmEdicao ?? undefined} salvando={salvando} onSubmit={salvar} onCancelar={fecharForm} />
      </div>
    );
  }

  return (
    <>
      <div className="card p-3 p-md-4 border-0 shadow-sm">
        <FiltroToolbar
          busca={busca}
          onBuscaChange={setBusca}
          status={status}
          onStatusChange={setStatus}
          onNovo={abrirNovo}
          novoLabel="Novo Parceiro"
          buscaPlaceholder="Buscar por nome..."
        />
        {carregando
          ? <Spinner bloco rotulo="Carregando parceiros..." />
          : <ParceirosList
              parceiros={parceiros}
              organizacoes={organizacoes}
              onEditar={abrirEdicao}
              onAtivar={setParceiroParaAlternar}
              onInativar={setParceiroParaAlternar}
            />}
      </div>

      <ConfirmDialog
        aberto={parceiroParaAlternar !== null}
        titulo={parceiroParaAlternar?.ativo ? 'Inativar parceiro' : 'Ativar parceiro'}
        mensagem={parceiroParaAlternar?.ativo
          ? `O parceiro "${parceiroParaAlternar?.nome}" não poderá mais apontar horas. Deseja continuar?`
          : `O parceiro "${parceiroParaAlternar?.nome}" voltará a ficar disponível. Deseja continuar?`}
        textoConfirmar={parceiroParaAlternar?.ativo ? 'Inativar' : 'Ativar'}
        perigoso={parceiroParaAlternar?.ativo}
        carregando={salvando}
        onConfirmar={confirmarAlternarStatus}
        onCancelar={() => setParceiroParaAlternar(null)}
      />
    </>
  );
}
