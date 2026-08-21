import { NavLink } from 'react-router-dom';
import type { IconType } from 'react-icons';
import { FiClock, FiFolder, FiUsers, FiBriefcase, FiHome, FiLock, FiBarChart2, FiLink, FiFileText } from 'react-icons/fi';
import { useAuth } from '../../shared/context/AuthContext';
import type { Perfil } from '../../shared/types/Auth';
import styles from './Sidebar.module.css';

interface NavItem {
  to: string;
  label: string;
  Icon: IconType;
  perfis: Perfil[];
}

const ITENS: NavItem[] = [
  { to: '/', label: 'Apontamentos', Icon: FiClock, perfis: ['AdminGeral', 'Administrador', 'Gestor', 'Colaborador'] },
  { to: '/dashboard', label: 'Dashboard', Icon: FiBarChart2, perfis: ['AdminGeral', 'Administrador', 'Gestor', 'Colaborador'] },
  { to: '/relatorios', label: 'Relatórios', Icon: FiFileText, perfis: ['AdminGeral', 'Administrador', 'Gestor', 'Colaborador'] },
  { to: '/projetos', label: 'Projetos', Icon: FiFolder, perfis: ['AdminGeral', 'Administrador'] },
  { to: '/parceiros', label: 'Parceiros', Icon: FiUsers, perfis: ['AdminGeral', 'Administrador'] },
  { to: '/contas', label: 'Contas', Icon: FiBriefcase, perfis: ['AdminGeral', 'Administrador'] },
  { to: '/organizacao', label: 'Organização', Icon: FiHome, perfis: ['AdminGeral', 'Administrador'] },
  { to: '/usuarios', label: 'Usuários', Icon: FiLock, perfis: ['AdminGeral', 'Administrador'] },
  { to: '/vinculos', label: 'Vínculos', Icon: FiLink, perfis: ['AdminGeral'] },
];

export function Sidebar({ aberta, onFechar }: { aberta: boolean; onFechar: () => void }) {
  const { usuario } = useAuth();
  if (!usuario) return null;

  const itensVisiveis = ITENS.filter((item) => item.perfis.includes(usuario.perfil));

  return (
    <>
      {aberta && <div className={`${styles.overlay} d-md-none`} onClick={onFechar} />}
      <aside className={`${styles.sidebar} d-flex flex-column gap-4 p-3 ${aberta ? styles.aberta : ''}`}>
        <div className="d-flex align-items-center gap-2 px-1">
          <span className={`${styles.logoMark} d-inline-flex align-items-center justify-content-center rounded-3 fw-bold flex-shrink-0`}>AO</span>
          <span className="text-white fw-semibold">Action Orange</span>
        </div>

        <nav className="d-flex flex-column gap-1 flex-grow-1">
          {itensVisiveis.map(({ to, label, Icon }) => (
            <NavLink
              key={to}
              to={to}
              end={to === '/'}
              className={({ isActive }) => `${styles.link} d-flex align-items-center gap-2 px-2 py-2 rounded-2 ${isActive ? styles.linkActive : ''}`}
              onClick={onFechar}
            >
              <Icon size={16} aria-hidden="true" />
              {label}
            </NavLink>
          ))}
        </nav>

        <div className="px-1">
          <span className={`badge rounded-pill ${styles.perfilBadge}`}>{usuario.perfil}</span>
        </div>
      </aside>
    </>
  );
}
