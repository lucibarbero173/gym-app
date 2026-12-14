import { BrowserRouter, Navigate, Route, Routes } from 'react-router'
import { AuthProvider } from './auth/AuthContext'
import { rutaInicio, useAuth } from './auth/useAuth'
import { RequireRole } from './auth/RequireRole'
import { AdminLayout } from './layouts/AdminLayout'
import { ProfesorLayout } from './layouts/ProfesorLayout'
import { SocioLayout } from './layouts/SocioLayout'
import { TemaProvider } from './tema/TemaProvider'
import { MiCuenta } from './pages/MiCuenta'
import { ConfirmarEmail } from './pages/ConfirmarEmail'
import { Login } from './pages/Login'
import { OlvidePassword } from './pages/OlvidePassword'
import { RestablecerPassword } from './pages/RestablecerPassword'
import { Kiosco } from './pages/Kiosco'
import { Asistencias } from './pages/admin/Asistencias'
import { Cuotas } from './pages/admin/Cuotas'
import { Dispositivos } from './pages/admin/Dispositivos'
import { AdminInicio } from './pages/admin/Inicio'
import { Pagos } from './pages/admin/Pagos'
import { Planes } from './pages/admin/Planes'
import { SocioFicha } from './pages/admin/SocioFicha'
import { SocioForm } from './pages/admin/SocioForm'
import { Socios } from './pages/admin/Socios'
import { ProfesorInicio } from './pages/profesor/Inicio'
import { SocioInicio } from './pages/socio/Inicio'
import { MisAsistencias } from './pages/socio/MisAsistencias'
import { MiQr } from './pages/socio/MiQr'
import { MisDatos } from './pages/socio/MisDatos'
import { MisPagos } from './pages/socio/MisPagos'

function Raiz() {
  const { usuario } = useAuth()
  return <Navigate to={usuario ? rutaInicio(usuario.rol) : '/login'} replace />
}

export default function App() {
  return (
    <TemaProvider>
    <AuthProvider>
      <BrowserRouter>
        <Routes>
          <Route path="/" element={<Raiz />} />
          <Route path="/login" element={<Login />} />
          <Route path="/olvide-password" element={<OlvidePassword />} />
          <Route path="/restablecer-password" element={<RestablecerPassword />} />
          <Route path="/confirmar-email" element={<ConfirmarEmail />} />
          <Route path="/kiosco" element={<Kiosco />} />

          <Route element={<RequireRole rol="Administrador" />}>
            <Route path="/admin" element={<AdminLayout />}>
              <Route index element={<AdminInicio />} />
              <Route path="socios" element={<Socios />} />
              <Route path="socios/nuevo" element={<SocioForm />} />
              <Route path="socios/:id" element={<SocioFicha />} />
              <Route path="socios/:id/editar" element={<SocioForm />} />
              <Route path="cuotas" element={<Cuotas />} />
              <Route path="pagos" element={<Pagos />} />
              <Route path="asistencias" element={<Asistencias />} />
              <Route path="dispositivos" element={<Dispositivos />} />
              <Route path="planes" element={<Planes />} />
              <Route path="cuenta" element={<MiCuenta />} />
            </Route>
          </Route>

          <Route element={<RequireRole rol="Profesor" />}>
            <Route path="/profesor" element={<ProfesorLayout />}>
              <Route index element={<ProfesorInicio />} />
              <Route path="cuenta" element={<MiCuenta />} />
            </Route>
          </Route>

          <Route element={<RequireRole rol="Socio" />}>
            <Route path="/socio" element={<SocioLayout />}>
              <Route index element={<SocioInicio />} />
              <Route path="qr" element={<MiQr />} />
              <Route path="asistencias" element={<MisAsistencias />} />
              <Route path="pagos" element={<MisPagos />} />
              <Route path="datos" element={<MisDatos />} />
            </Route>
          </Route>

          <Route path="*" element={<Raiz />} />
        </Routes>
      </BrowserRouter>
    </AuthProvider>
    </TemaProvider>
  )
}
