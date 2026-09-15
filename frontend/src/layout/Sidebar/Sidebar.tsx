import { NavLink } from 'react-router-dom';
import type { IconType } from 'react-icons';
import { FiClock, FiFolder, FiUsers, FiBriefcase, FiHome, FiLock, FiBarChart2, FiFileText, FiLayers } from 'react-icons/fi';
import { useAuth } from '../../shared/context/AuthContext';
import type { Perfil } from '../../shared/types/Auth';
import styles from './Sidebar.module.css';

interface NavItem {
  to: string;
  label: string;
  Icon: IconType;
  perfis: Perfil[];
}

const TODOS: Perfil[] = ['AdminGeral', 'Administrador', 'Gestor', 'Colaborador'];

const SECOES: { titulo: string; descricao: string; itens: NavItem[] }[] = [
  {
    // Consolidada entre todas as organizações do usuário.
    titulo: 'Minha área',
    descricao: 'Todas as suas organizações',
    itens: [
      { to: '/', label: 'Apontamentos', Icon: FiClock, perfis: TODOS },
      { to: '/meus-projetos', label: 'Meus Projetos', Icon: FiLayers, perfis: TODOS },
    ],
  },
  {
    // Dados da organização selecionada no topo.
    titulo: 'Gestão',
    descricao: 'Organização ativa',
    itens: [
      { to: '/dashboard', label: 'Dashboard', Icon: FiBarChart2, perfis: TODOS },
      { to: '/relatorios', label: 'Relatórios', Icon: FiFileText, perfis: TODOS },
      { to: '/projetos', label: 'Projetos', Icon: FiFolder, perfis: ['AdminGeral', 'Administrador'] },
      { to: '/parceiros', label: 'Parceiros', Icon: FiUsers, perfis: ['AdminGeral', 'Administrador'] },
      { to: '/contas', label: 'Contas', Icon: FiBriefcase, perfis: ['AdminGeral', 'Administrador'] },
      { to: '/organizacao', label: 'Organização', Icon: FiHome, perfis: ['AdminGeral', 'Administrador'] },
      { to: '/usuarios', label: 'Usuários', Icon: FiLock, perfis: ['AdminGeral', 'Administrador'] },
    ],
  },
];

export function Sidebar({ aberta, onFechar }: { aberta: boolean; onFechar: () => void }) {
  const { usuario } = useAuth();
  if (!usuario) return null;

  const secoesVisiveis = SECOES
    .map((secao) => ({ ...secao, itens: secao.itens.filter((item) => item.perfis.includes(usuario.perfil)) }))
    .filter((secao) => secao.itens.length > 0);

  return (
    <>
      {aberta && <div className={`${styles.overlay} d-md-none`} onClick={onFechar} />}
      <aside className={`${styles.sidebar} d-flex flex-column gap-4 p-3 ${aberta ? styles.aberta : ''}`}>
        <div className="d-flex align-items-center gap-2 px-1">
          <span className={`${styles.logoMark} d-inline-flex align-items-center justify-content-center rounded-3 fw-bold flex-shrink-0`}>AO</span>
          <span className="text-white fw-semibold">Action Orange</span>
        </div>

        <nav className="d-flex flex-column gap-3 flex-grow-1">
          {secoesVisiveis.map((secao) => (
            <div key={secao.titulo} className="d-flex flex-column gap-1" role="group" aria-label={secao.titulo}>
              <div className={`${styles.secao} px-2`} title={secao.descricao}>{secao.titulo}</div>
              {secao.itens.map(({ to, label, Icon }) => (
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
            </div>
          ))}
        </nav>

        <div className="px-1">
          <span className={`badge rounded-pill ${styles.perfilBadge}`}>{usuario.perfil}</span>
        </div>
      </aside>
    </>
  );
}
