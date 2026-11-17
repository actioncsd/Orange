import { useState } from 'react';
import { FiMenu, FiMoon, FiSun, FiLogOut } from 'react-icons/fi';
import { useAuth } from '../../shared/context/AuthContext';
import { useTheme } from '../../shared/context/ThemeContext';
import { OrganizacaoSwitcher } from './OrganizacaoSwitcher';
import styles from './Topbar.module.css';

interface TopbarProps {
  titulo: string;
  onAbrirMenu: () => void;
  mostrarSeletorOrganizacao?: boolean;
}

function iniciais(nome: string): string {
  const partes = nome.trim().split(/\s+/);
  return ((partes[0]?.[0] ?? '') + (partes[1]?.[0] ?? '')).toUpperCase();
}

export function Topbar({ titulo, onAbrirMenu, mostrarSeletorOrganizacao = false }: TopbarProps) {  
  const { usuario, ehAdminPlataforma, logout } = useAuth();
  const papel = usuario?.perfil ?? (ehAdminPlataforma ? 'Admin da plataforma' : '');
  const { tema, alternarTema } = useTheme();
  const [menuAberto, setMenuAberto] = useState(false);

  return (
    <header className={`${styles.topbar} d-flex align-items-center justify-content-between gap-3 px-3 px-md-4 py-2`}>
      <div className="d-flex align-items-center gap-2 min-w-0">
        <button className="btn btn-sm btn-outline-secondary d-md-none" aria-label="Abrir menu" onClick={onAbrirMenu}>
          <FiMenu aria-hidden="true" />
        </button>
        <h2 className="h6 mb-0 text-truncate d-none d-sm-block">{titulo}</h2>
        {mostrarSeletorOrganizacao && <OrganizacaoSwitcher />}
      </div>

      <div className="d-flex align-items-center gap-2 flex-shrink-0">
        <button
          className="btn btn-sm btn-outline-secondary"
          onClick={alternarTema}
          aria-label={tema === 'light' ? 'Ativar modo escuro' : 'Ativar modo claro'}
          title={tema === 'light' ? 'Ativar modo escuro' : 'Ativar modo claro'}
        >
          {tema === 'light' ? <FiMoon aria-hidden="true" /> : <FiSun aria-hidden="true" />}
        </button>

        <div className="position-relative">
          <button className="btn btn-sm btn-light d-flex align-items-center gap-2" onClick={() => setMenuAberto((atual) => !atual)}>
            <span className={`${styles.avatar} d-inline-flex align-items-center justify-content-center rounded-circle text-white fw-bold flex-shrink-0`}>
              {iniciais(usuario?.nome ?? '?')}
            </span>
            <span className="d-none d-sm-flex flex-column align-items-start lh-sm">
              <span className="fw-semibold small">{usuario?.nome}</span>
              <span className="text-muted" style={{ fontSize: '0.7rem' }}>{papel}</span>
            </span>
          </button>

          {menuAberto && (
            <div className={`${styles.dropdown} position-absolute end-0 mt-2 p-2 rounded-3 shadow`} role="menu">
              <div className="text-muted small px-2 pb-2 mb-2 border-bottom text-break">{usuario?.email}</div>
              <button className="btn btn-sm btn-outline-danger w-100 d-flex align-items-center justify-content-center gap-2" onClick={logout}>
                <FiLogOut aria-hidden="true" /> Sair
              </button>
            </div>
          )}
        </div>
      </div>
    </header>
  );
}
