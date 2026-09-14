import { CadastroParceiro } from './pages/CadastroParceiro/CadastroParceiro';
import { BrowserRouter, Route, Routes } from 'react-router-dom';
import { AuthProvider } from './shared/context/AuthContext';
import { ThemeProvider } from './shared/context/ThemeContext';
import { ToastProvider } from './shared/context/ToastContext';
import { ProtectedRoute } from './shared/routes/ProtectedRoute';
import { AppLayout } from './layout/AppLayout/AppLayout';
import { Login } from './pages/Login/Login';
import { Registrar } from './pages/Registrar/Registrar';
import { Apontamentos } from './pages/Apontamentos/Apontamentos';
import { Dashboard } from './pages/Dashboard/Dashboard';
import { Projetos } from './pages/Projetos/Projetos';
import { Parceiros } from './pages/Parceiros/Parceiros';
import { Contas } from './pages/Contas/Contas';
import { Organizacao } from './pages/Organizacao/Organizacao';
import { Usuarios } from './pages/Usuarios/Usuarios';
import { Vinculos } from './pages/Vinculos/Vinculos';
import { Relatorios } from './pages/Relatorios/Relatorios';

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
              <Route path="/cadastro-parceiro" element={<CadastroParceiro />} />

              <Route element={<ProtectedRoute perfisPermitidos={[...TODOS_OS_PERFIS]} />}>
                <Route element={<AppLayout />}>
                  <Route path="/" element={<Apontamentos />} />
                  <Route path="/dashboard" element={<Dashboard />} />
                  <Route path="/relatorios" element={<Relatorios />} />

                  <Route element={<ProtectedRoute perfisPermitidos={['AdminGeral', 'Administrador']} />}>
                    <Route path="/projetos" element={<Projetos />} />
                    <Route path="/parceiros" element={<Parceiros />} />
                    <Route path="/contas" element={<Contas />} />
                    <Route path="/usuarios" element={<Usuarios />} />
                    <Route path="/organizacao" element={<Organizacao />} />
                  </Route>

                  <Route element={<ProtectedRoute perfisPermitidos={['Gestor']} />}>
                    <Route path="/vinculos" element={<Vinculos />} />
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
