import { useState } from 'react';
import { Outlet, useLocation } from 'react-router-dom';
import { useAuth } from '../../shared/context/AuthContext';
import { Sidebar } from '../Sidebar/Sidebar';
import { Topbar } from '../Topbar/Topbar';

const TITULOS: Record<string, string> = {
  '/apontamentos': 'Apontamentos',
  '/meus-projetos': 'Meus Projetos',
  '/dashboard': 'Dashboard',
  '/relatorios': 'Relatórios',
  '/projetos': 'Projetos',
  '/equipe': 'Equipe',
  '/equipe/vinculos': 'Vínculos',
  '/contas': 'Contas',
  '/organizacao': 'Organização',
  '/organizacoes/nova': 'Nova organização',
  '/plataforma': 'Plataforma',
};

function tituloDaRota(caminho: string): string {
  if (TITULOS[caminho]) return TITULOS[caminho];
  if (caminho.startsWith('/projetos/')) return 'Projeto';
  return 'Action Orange';
}

export function AppLayout() {
  const [menuAberto, setMenuAberto] = useState(false);
  const location = useLocation();
  const { usuario } = useAuth();
  const titulo = tituloDaRota(location.pathname);
  const mostrarSeletorOrganizacao = location.pathname === '/organizacao';

  return (
    <div className="d-flex" style={{ minHeight: '100svh' }}>
      <Sidebar aberta={menuAberto} onFechar={() => setMenuAberto(false)} />
      <div className="d-flex flex-column flex-grow-1 min-w-0">
        <Topbar
          titulo={titulo}
          onAbrirMenu={() => setMenuAberto(true)}
          mostrarSeletorOrganizacao={mostrarSeletorOrganizacao}
        />        
        <main className="flex-grow-1 p-3 p-md-4 overflow-auto">
          {/* Trocar de organização remonta a página, que recarrega os dados já com a nova organização. */}
          <Outlet key={usuario?.organizacaoId ?? 'sem-organizacao'} />
        </main>
      </div>
    </div>
  );
}
