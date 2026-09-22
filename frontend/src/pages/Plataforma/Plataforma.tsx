import { useCallback, useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { OrganizacoesPlataformaList } from './components/OrganizacoesPlataformaList/OrganizacoesPlataformaList';
import { FiltroToolbar } from '../../shared/components/FiltroToolbar/FiltroToolbar';
import type { FiltroStatus } from '../../shared/components/FiltroToolbar/FiltroToolbar';
import { ConfirmDialog } from '../../shared/components/ConfirmDialog/ConfirmDialog';
import { Spinner } from '../../shared/components/Spinner/Spinner';
import { plataformaService } from '../../shared/services/plataformaService';
import type { OrganizacaoPlataforma, OrganizacaoPlataformaDetalhe } from '../../shared/types/Plataforma';
import { mensagemDeErro } from '../../shared/utils/erroApi';
import { statusParaAtivo } from '../../shared/utils/filtroStatus';
import { useDebouncedValue } from '../../shared/hooks/useDebouncedValue';
import { useToast } from '../../shared/context/ToastContext';

const ROTULOS_STATUS: Record<FiltroStatus, string> = { ativos: 'Ativas', inativos: 'Suspensas', todos: 'Todas' };

/** Backoffice da plataforma: acompanhar as organizações e suspender ou reativar o acesso a elas. */
export function Plataforma() {
  const { mostrarSucesso, mostrarErro } = useToast();
  const [organizacoes, setOrganizacoes] = useState<OrganizacaoPlataforma[]>([]);
  const [busca, setBusca] = useState('');
  const [status, setStatus] = useState<FiltroStatus>('todos');
  const buscaDebounced = useDebouncedValue(busca);
  const [carregando, setCarregando] = useState(true);

  const [expandidaId, setExpandidaId] = useState<string | null>(null);
  const [detalhe, setDetalhe] = useState<OrganizacaoPlataformaDetalhe | null>(null);
  const [paraAlternar, setParaAlternar] = useState<OrganizacaoPlataforma | null>(null);
  const [processandoId, setProcessandoId] = useState<string | null>(null);

  const carregar = useCallback(async () => {
    setCarregando(true);
    try {
      setOrganizacoes(await plataformaService.listarOrganizacoes({ busca: buscaDebounced || undefined, ativo: statusParaAtivo(status) }));
    } catch {
      mostrarErro('Não foi possível carregar as organizações.');
    } finally {
      setCarregando(false);
    }
  }, [buscaDebounced, status, mostrarErro]);

  useEffect(() => {
    carregar();
  }, [carregar]);

  async function alternarDetalhe(organizacao: OrganizacaoPlataforma) {
    if (expandidaId === organizacao.id) {
      setExpandidaId(null);
      return;
    }

    setExpandidaId(organizacao.id);
    setDetalhe(null);
    try {
      setDetalhe(await plataformaService.obterOrganizacao(organizacao.id));
    } catch (erro) {
      setExpandidaId(null);
      mostrarErro(mensagemDeErro(erro, 'Não foi possível carregar os administradores.'));
    }
  }

  async function confirmarAlternarStatus() {
    if (!paraAlternar) return;
    const organizacao = paraAlternar;

    setProcessandoId(organizacao.id);
    try {
      const atualizada = organizacao.ativo
        ? await plataformaService.suspender(organizacao.id)
        : await plataformaService.reativar(organizacao.id);

      mostrarSucesso(atualizada.ativo ? `${atualizada.nome} foi reativada.` : `${atualizada.nome} foi suspensa.`);
      setParaAlternar(null);
      await carregar();
    } catch (erro) {
      mostrarErro(mensagemDeErro(erro, 'Não foi possível alterar o status da organização.'));
    } finally {
      setProcessandoId(null);
    }
  }

  const suspensas = organizacoes.filter((organizacao) => !organizacao.ativo).length;
  // Base recém-criada: sem o convite para criar a primeira organização, o admin da plataforma fica sem caminho.
  const baseVazia = organizacoes.length === 0 && !buscaDebounced && status === 'todos';

  return (
    <>
      <div className="card p-3 p-md-4 border-0 shadow-sm">
        <div className="d-flex flex-wrap justify-content-between align-items-baseline gap-2 mb-3">
          <h2 className="h5 mb-0">Organizações</h2>
          {!carregando && (
            <span className="small text-muted">
              {organizacoes.length} {organizacoes.length === 1 ? 'organização' : 'organizações'}
              {suspensas > 0 && ` · ${suspensas} ${suspensas === 1 ? 'suspensa' : 'suspensas'}`}
            </span>
          )}
        </div>

        <FiltroToolbar
          busca={busca}
          onBuscaChange={setBusca}
          status={status}
          onStatusChange={setStatus}
          rotulosStatus={ROTULOS_STATUS}
          buscaPlaceholder="Nome, razão social ou CNPJ completo..."
        />

        {carregando ? (
          <Spinner bloco rotulo="Carregando organizações..." />
        ) : baseVazia ? (
          <div className="text-center py-5">
            <p className="mb-1">Nenhuma organização cadastrada ainda.</p>
            <p className="text-muted small">Cada organização também pode se cadastrar sozinha pela tela de registro.</p>
            <Link to="/organizacoes/nova" className="btn btn-primary mt-2">Criar a primeira organização</Link>
          </div>
        ) : (
          <OrganizacoesPlataformaList
            organizacoes={organizacoes}
            expandidaId={expandidaId}
            detalhe={detalhe}
            processandoId={processandoId}
            onAlternarDetalhe={alternarDetalhe}
            onAlternarStatus={setParaAlternar}
          />
        )}
      </div>

      <ConfirmDialog
        aberto={paraAlternar !== null}
        titulo={paraAlternar?.ativo ? 'Suspender organização' : 'Reativar organização'}
        mensagem={paraAlternar?.ativo
          ? `Todos os membros de "${paraAlternar?.nome}" perdem o acesso a ela: sessões abertas caem e convites pendentes deixam de valer. Os dados são mantidos e a organização pode ser reativada. Deseja continuar?`
          : `Os membros de "${paraAlternar?.nome}" voltam a acessar a organização. Deseja continuar?`}
        textoConfirmar={paraAlternar?.ativo ? 'Suspender' : 'Reativar'}
        perigoso={paraAlternar?.ativo}
        carregando={processandoId !== null}
        onConfirmar={confirmarAlternarStatus}
        onCancelar={() => setParaAlternar(null)}
      />
    </>
  );
}
