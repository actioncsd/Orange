import { Navigate, Outlet, useLocation } from 'react-router-dom';
import { useAuth } from '../context/AuthContext';
import { Spinner } from '../components/Spinner/Spinner';
import type { Perfil } from '../types/Auth';

interface ProtectedRouteProps {
  perfisPermitidos?: Perfil[];
}

export function ProtectedRoute({ perfisPermitidos }: ProtectedRouteProps) {
  const { usuario, isAuthenticated, carregando } = useAuth();
  const location = useLocation();

  // Enquanto a sessão do cookie é consultada, não dá para saber se o usuário está logado: não redireciona ainda.
  if (carregando) {
    return <Spinner bloco rotulo="Carregando sessão..." />;
  }

  if (!isAuthenticated || !usuario) {
    return <Navigate to="/login" replace state={{ from: location.pathname }} />;
  }

  // O perfil é o da organização ativa: trocar de organização pode mudar o que o usuário acessa.
  if (perfisPermitidos && !perfisPermitidos.includes(usuario.perfil)) {
    return <Navigate to="/" replace />;
  }

  return <Outlet />;
}
