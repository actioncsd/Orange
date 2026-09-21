import { useState } from 'react';
import { FiCheck, FiChevronDown, FiPlus } from 'react-icons/fi';
import { useNavigate } from 'react-router-dom';
import { useAuth } from '../../shared/context/AuthContext';
import { useToast } from '../../shared/context/ToastContext';
import styles from './Topbar.module.css';

export function OrganizacaoSwitcher() {
  const { usuario, organizacoes, trocarOrganizacao } = useAuth();
  const { mostrarErro } = useToast();
  const navigate = useNavigate();
  const [aberto, setAberto] = useState(false);
  const [trocando, setTrocando] = useState(false);

  const ativa = organizacoes.find((organizacao) => organizacao.id === usuario?.organizacaoId);

  async function selecionar(organizacaoId: string) {
    setAberto(false);
    if (organizacaoId === usuario?.organizacaoId) return;

    setTrocando(true);
    try {
      await trocarOrganizacao(organizacaoId);
      navigate('/', { replace: true });
    } catch {
      mostrarErro('Não foi possível trocar de organização. Seu acesso a ela pode ter sido removido.');
    } finally {
      setTrocando(false);
    }
  }

  function criarOrganizacao() {
    setAberto(false);
    navigate('/organizacoes/nova');
  }

  return (
    <div className="position-relative min-w-0">
      <button
        type="button"
        className="btn btn-sm btn-outline-secondary d-flex align-items-center gap-2 mw-100"
        onClick={() => setAberto((atual) => !atual)}
        disabled={trocando}
        aria-haspopup="menu"
        aria-expanded={aberto}
        aria-label="Organização ativa"
      >
        <span className="text-truncate">{trocando ? 'Trocando...' : (ativa?.nome ?? 'Sem organização')}</span>
        <FiChevronDown aria-hidden="true" className="flex-shrink-0" />
      </button>

      {aberto && (
        <div className={`${styles.dropdown} position-absolute start-0 mt-2 p-2 rounded-3 shadow`} role="menu">
          <div className="text-muted small px-2 pb-2">Suas organizações</div>
          {organizacoes.map((organizacao) => (
            <button
              key={organizacao.id}
              type="button"
              role="menuitemradio"
              aria-checked={organizacao.id === usuario?.organizacaoId}
              className="btn btn-sm btn-light w-100 d-flex align-items-center justify-content-between gap-2 text-start mb-1"
              onClick={() => selecionar(organizacao.id)}
            >
              <span className="d-flex flex-column lh-sm min-w-0">
                <span className="text-truncate">{organizacao.nome}</span>
                <span className="text-muted" style={{ fontSize: '0.7rem' }}>{organizacao.perfil}</span>
              </span>
              {organizacao.id === usuario?.organizacaoId && <FiCheck aria-hidden="true" className="flex-shrink-0" />}
            </button>
          ))}
          <button
            type="button"
            role="menuitem"
            className="btn btn-sm btn-outline-primary w-100 d-flex align-items-center justify-content-center gap-2 mt-2"
            onClick={criarOrganizacao}
          >
            <FiPlus aria-hidden="true" /> Nova organização
          </button>
        </div>
      )}
    </div>
  );
}
