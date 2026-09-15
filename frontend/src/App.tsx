import { BrowserRouter, Route, Routes } from 'react-router-dom';
import { AuthProvider } from './shared/context/AuthContext';
import { ThemeProvider } from './shared/context/ThemeContext';
import { ToastProvider } from './shared/context/ToastContext';
import { ProtectedRoute } from './shared/routes/ProtectedRoute';
import { AppLayout } from './layout/AppLayout/AppLayout';
import { Login } from './pages/Login/Login';
import { Registrar } from './pages/Registrar/Registrar';
import { AceitarConvite } from './pages/AceitarConvite/AceitarConvite';
import { Apontamentos } from './pages/Apontamentos/Apontamentos';
import { MeusProjetos } from './pages/MeusProjetos/MeusProjetos';
import { Dashboard } from './pages/Dashboard/Dashboard';
import { Projetos } from './pages/Projetos/Projetos';
import { Parceiros } from './pages/Parceiros/Parceiros';
import { Contas } from './pages/Contas/Contas';
import { Organizacao } from './pages/Organizacao/Organizacao';
import { Usuarios } from './pages/Usuarios/Usuarios';
import { Relatorios } from './pages/Relatorios/Relatorios';
import { NovaOrganizacao } from './pages/NovaOrganizacao/NovaOrganizacao';

const TODOS_OS_PERFIS = ['AdminGeral', 'Administrador', 'Gestor', 'Colaborador'] as const;

function App() {
  return (
    <ThemeProvider>
      <ToastProvider>
        <AuthProvider>
          <BrowserRouter>
            <Routes>
              <Route path="/login" element={<Login />} />
              <Route path="/registrar" element={<Registrar />} />
              <Route path="/convite" element={<AceitarConvite />} />
              {/* Links de convites enviados antes da Fase 4 apontam para esta rota. */}
              <Route path="/cadastro-parceiro" element={<AceitarConvite />} />

              <Route element={<ProtectedRoute perfisPermitidos={[...TODOS_OS_PERFIS]} />}>
                <Route element={<AppLayout />}>
                  <Route path="/" element={<Apontamentos />} />
                  <Route path="/meus-projetos" element={<MeusProjetos />} />
                  <Route path="/dashboard" element={<Dashboard />} />
                  <Route path="/relatorios" element={<Relatorios />} />
                  <Route path="/organizacoes/nova" element={<NovaOrganizacao />} />

                  <Route element={<ProtectedRoute perfisPermitidos={['AdminGeral', 'Administrador']} />}>
                    <Route path="/projetos" element={<Projetos />} />
                    <Route path="/parceiros" element={<Parceiros />} />
                    <Route path="/contas" element={<Contas />} />
                    <Route path="/usuarios" element={<Usuarios />} />
                    <Route path="/organizacao" element={<Organizacao />} />
                  </Route>
                </Route>
              </Route>
            </Routes>
          </BrowserRouter>
        </AuthProvider>
      </ToastProvider>
    </ThemeProvider>
  );
}

export default App;
