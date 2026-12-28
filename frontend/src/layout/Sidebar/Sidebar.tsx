import { NavLink } from 'react-router-dom';
import type { IconType } from 'react-icons';
import { FiClock, FiFolder, FiUsers, FiBriefcase, FiHome, FiBarChart2, FiFileText, FiLayers, FiShield, FiSliders, FiTag, FiGrid } from 'react-icons/fi';
import { useAuth } from '../../shared/context/AuthContext';
import { PERFIS } from '../../shared/types/Auth';
import type { Perfil } from '../../shared/types/Auth';
import styles from './Sidebar.module.css';

interface NavItem {
  to: string;
  label: string;
  Icon: IconType;
  perfis: readonly Perfil[];
  /** Só fica ativo no endereço exato: outro item do menu usa um endereço abaixo deste. */
  exato?: boolean;
}

interface Secao {
  titulo: string;
  descricao: string;
  itens: NavItem[];
  /** Seções de organização só aparecem com uma organização ativa; a da plataforma, só para o admin da plataforma. */
  tipo: 'organizacao' | 'plataforma';
}

const SECOES: Secao[] = [
  {
    // Consolidada entre todas as organizações do usuário.
    titulo: 'Minha área',
    descricao: 'Todas as suas organizações',
    tipo: 'organizacao',
    itens: [
      { to: '/apontamentos', label: 'Apontamentos', Icon: FiClock, perfis: PERFIS },
      { to: '/meus-projetos', label: 'Meus Projetos', Icon: FiLayers, perfis: PERFIS },
    ],
  },
  {
    // Dados da organização ativa (a troca é feita na página Organização).
    titulo: 'Gestão',
    descricao: 'Organização ativa',
    tipo: 'organizacao',
    itens: [
      { to: '/dashboard', label: 'Dashboard', Icon: FiBarChart2, perfis: PERFIS },
      { to: '/relatorios', label: 'Relatórios', Icon: FiFileText, perfis: PERFIS },
      { to: '/projetos', label: 'Projetos', Icon: FiFolder, perfis: ['Administrador', 'Gestor'] },
      { to: '/equipe', label: 'Equipe', Icon: FiUsers, perfis: ['Administrador'], exato: true },
      { to: '/equipe/vinculos', label: 'Vínculos', Icon: FiGrid, perfis: ['Administrador', 'Gestor'] },
      { to: '/contas', label: 'Contas', Icon: FiBriefcase, perfis: ['Administrador'] },
      { to: '/organizacao', label: 'Organização', Icon: FiHome, perfis: ['Administrador'] },
    ],
  },
  {
    titulo: 'Configurações',
    descricao: 'Padrões da organização ativa',
    tipo: 'organizacao',
    itens: [
      { to: '/configuracoes/tipos-gerente', label: 'Tipos de Gerente', Icon: FiSliders, perfis: ['Administrador'] },
      { to: '/configuracoes/tipos-projeto', label: 'Tipos de Projeto', Icon: FiTag, perfis: ['Administrador'] },
    ],
  },
  {
    titulo: 'Plataforma',
    descricao: 'Backoffice da plataforma',
    tipo: 'plataforma',
    itens: [{ to: '/plataforma', label: 'Organizações', Icon: FiShield, perfis: PERFIS }],
  },
];

export function Sidebar({ aberta, onFechar }: { aberta: boolean; onFechar: () => void }) {
  const { usuario, ehAdminPlataforma } = useAuth();
  if (!usuario) return null;

  const { perfil } = usuario;

  const secoesVisiveis = SECOES
    .filter((secao) => (secao.tipo === 'plataforma' ? ehAdminPlataforma : perfil !== null))
    .map((secao) => ({
      ...secao,
      itens: secao.tipo === 'plataforma' ? secao.itens : secao.itens.filter((item) => perfil !== null && item.perfis.includes(perfil)),
    }))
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
              {secao.itens.map(({ to, label, Icon, exato }) => (
                <NavLink
                  key={to}
                  to={to}
                  end={exato}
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

        <div className="px-1 d-flex flex-wrap gap-1">
          {perfil && <span className={`badge rounded-pill ${styles.perfilBadge}`}>{perfil}</span>}
          {ehAdminPlataforma && <span className={`badge rounded-pill ${styles.perfilBadge}`}>Admin da plataforma</span>}
        </div>
      </aside>
    </>
  );
}
