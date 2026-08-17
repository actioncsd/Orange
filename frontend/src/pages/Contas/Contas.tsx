import { useCallback, useEffect, useState } from 'react';
import { ContaForm } from './components/ContaForm/ContaForm';
import type { ContaFormValues } from './components/ContaForm/ContaForm';
import { ContasList } from './components/ContasList/ContasList';
import { contasService } from '../../shared/services/contasService';
import { organizacoesService } from '../../shared/services/organizacoesService';
import type { Conta } from '../../shared/types/Conta';
import { FiltroToolbar } from '../../shared/components/FiltroToolbar/FiltroToolbar';
import type { FiltroStatus } from '../../shared/components/FiltroToolbar/FiltroToolbar';
import { ConfirmDialog } from '../../shared/components/ConfirmDialog/ConfirmDialog';
import { Spinner } from '../../shared/components/Spinner/Spinner';
import { statusParaAtivo } from '../../shared/utils/filtroStatus';
import { useDebouncedValue } from '../../shared/hooks/useDebouncedValue';
import { useToast } from '../../shared/context/ToastContext';
import { useAuth } from '../../shared/context/AuthContext';

export function Contas() {
  const { usuario } = useAuth();
  const ehAdminGeral = usuario?.perfil === 'AdminGeral';
  const { mostrarSucesso, mostrarErro } = useToast();
  const [contas, setContas] = useState<Conta[]>([]);
  const [organizacoes, setOrganizacoes] = useState<Record<string, string> | undefined>(undefined);
  const [busca, setBusca] = useState('');
  const [status, setStatus] = useState<FiltroStatus>('ativos');
  const buscaDebounced = useDebouncedValue(busca);

  const [carregando, setCarregando] = useState(true);
  const [salvando, setSalvando] = useState(false);
  const [mostrarForm, setMostrarForm] = useState(false);
  const [contaEmEdicao, setContaEmEdicao] = useState<Conta | null>(null);
  const [contaParaAlternar, setContaParaAlternar] = useState<Conta | null>(null);

  const carregar = useCallback(async () => {
    setCarregando(true);
    try {
      setContas(await contasService.search({ busca: buscaDebounced || undefined, ativo: statusParaAtivo(status) }));
    } catch {
      mostrarErro('Não foi possível carregar as contas.');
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
    setContaEmEdicao(null);
    setMostrarForm(true);
  }

  function abrirEdicao(conta: Conta) {
    setContaEmEdicao(conta);
    setMostrarForm(true);
  }

  function fecharForm() {
    setMostrarForm(false);
    setContaEmEdicao(null);
  }

  async function salvar(values: ContaFormValues) {
    setSalvando(true);
    try {
      if (contaEmEdicao) {
        await contasService.update(contaEmEdicao.id, values);
        mostrarSucesso('Conta atualizada com sucesso.');
      } else {
        await contasService.create(values);
        mostrarSucesso('Conta cadastrada com sucesso.');
      }
      fecharForm();
      await carregar();
    } catch {
      mostrarErro('Não foi possível salvar a conta. Verifique os dados informados.');
    } finally {
      setSalvando(false);
    }
  }

  async function confirmarAlternarStatus() {
    if (!contaParaAlternar) return;

    setSalvando(true);
    try {
      if (contaParaAlternar.ativo) {
        await contasService.inativar(contaParaAlternar.id);
        mostrarSucesso('Conta inativada.');
      } else {
        await contasService.ativar(contaParaAlternar.id);
        mostrarSucesso('Conta ativada.');
      }
      setContaParaAlternar(null);
      await carregar();
    } catch {
      mostrarErro('Não foi possível alterar o status da conta.');
    } finally {
      setSalvando(false);
    }
  }

  if (mostrarForm) {
    return (
      <div className="card p-3 p-md-4 border-0 shadow-sm">
        <h2 className="h5 mb-3">{contaEmEdicao ? 'Editar Conta' : 'Nova Conta'}</h2>
        <ContaForm valoresIniciais={contaEmEdicao ?? undefined} salvando={salvando} onSubmit={salvar} onCancelar={fecharForm} />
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
          novoLabel="Nova Conta"
          buscaPlaceholder="Buscar por nome ou razão social..."
        />
        {carregando
          ? <Spinner bloco rotulo="Carregando contas..." />
          : <ContasList
              contas={contas}
              organizacoes={organizacoes}
              onEditar={abrirEdicao}
              onAtivar={setContaParaAlternar}
              onInativar={setContaParaAlternar}
            />}
      </div>

      <ConfirmDialog
        aberto={contaParaAlternar !== null}
        titulo={contaParaAlternar?.ativo ? 'Inativar conta' : 'Ativar conta'}
        mensagem={contaParaAlternar?.ativo
          ? `A conta "${contaParaAlternar?.nome}" deixará de aparecer nas listagens e seleções. Deseja continuar?`
          : `A conta "${contaParaAlternar?.nome}" voltará a ficar disponível. Deseja continuar?`}
        textoConfirmar={contaParaAlternar?.ativo ? 'Inativar' : 'Ativar'}
        perigoso={contaParaAlternar?.ativo}
        carregando={salvando}
        onConfirmar={confirmarAlternarStatus}
        onCancelar={() => setContaParaAlternar(null)}
      />
    </>
  );
}
