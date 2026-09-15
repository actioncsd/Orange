import { Navigate, Outlet, useLocation } from 'react-router-dom';
import { useAuth } from '../context/AuthContext';
import { Spinner } from '../components/Spinner/Spinner';
import type { Perfil } from '../types/Auth';
import { paginaInicial } from './paginaInicial';

interface ProtectedRouteProps {
  /** Perfis aceitos na organização ativa (implica ter uma organização ativa). */
  perfisPermitidos?: Perfil[];
  /** Área que depende de uma organização ativa (Minha área e gestão). */
  exigeOrganizacao?: boolean;
  /** Backoffice da plataforma. */
  exigeAdminPlataforma?: boolean;
}

export function ProtectedRoute({ perfisPermitidos, exigeOrganizacao = false, exigeAdminPlataforma = false }: ProtectedRouteProps) {
  const { usuario, isAuthenticated, carregando, ehAdminPlataforma } = useAuth();
  const location = useLocation();

  // Enquanto a sessão do cookie é consultada, não dá para saber se o usuário está logado: não redireciona ainda.
  if (carregando) {
    return <Spinner bloco rotulo="Carregando sessão..." />;
  }

  if (!isAuthenticated || !usuario) {
    return <Navigate to="/login" replace state={{ from: location.pathname }} />;
  }

  const inicio = paginaInicial(usuario, ehAdminPlataforma);

  if (exigeAdminPlataforma && !ehAdminPlataforma) {
    return <Navigate to={inicio} replace />;
  }

  if ((exigeOrganizacao || perfisPermitidos) && !usuario.organizacaoId) {
    return <Navigate to={inicio} replace />;
  }

  // O perfil é o da organização ativa: trocar de organização pode mudar o que o usuário acessa.
  if (perfisPermitidos && (!usuario.perfil || !perfisPermitidos.includes(usuario.perfil))) {
    return <Navigate to={inicio} replace />;
  }

  return <Outlet />;
}
