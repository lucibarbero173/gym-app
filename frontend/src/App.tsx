import { Suspense } from 'react'
import { Cargando } from './components/ui'
import { BrowserRouter, Navigate, Route, Routes } from 'react-router'
import { perezoso } from './utils/perezoso'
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
import { Cuotas } from './pages/admin/Cuotas'
import { AdminInicio } from './pages/admin/Inicio'
import { Pagos } from './pages/admin/Pagos'
import { Planes } from './pages/admin/Planes'
import { SocioFicha } from './pages/admin/SocioFicha'
import { SocioForm } from './pages/admin/SocioForm'
import { Socios } from './pages/admin/Socios'
import { SocioInicio } from './pages/socio/Inicio'
import { MisDatos } from './pages/socio/MisDatos'
import { MisPagos } from './pages/socio/MisPagos'

/** Páginas que se descargan recién cuando se usan (cada rol baja solo lo suyo). */
const Kiosco = perezoso(() => import('./pages/Kiosco'), 'Kiosco')
const Horarios = perezoso(() => import('./pages/Horarios'), 'Horarios')
const Profesores = perezoso(() => import('./pages/admin/Profesores'), 'Profesores')
const Ejercicios = perezoso(() => import('./pages/entrenamiento/Ejercicios'), 'Ejercicios')
const RutinaEditor = perezoso(() => import('./pages/entrenamiento/RutinaEditor'), 'RutinaEditor')
const AlumnoFicha = perezoso(() => import('./pages/profesor/AlumnoFicha'), 'AlumnoFicha')
const Alumnos = perezoso(() => import('./pages/profesor/Alumnos'), 'Alumnos')
const Entrenar = perezoso(() => import('./pages/socio/Entrenar'), 'Entrenar')
const MiProgreso = perezoso(() => import('./pages/socio/MiProgreso'), 'MiProgreso')
const MiRutina = perezoso(() => import('./pages/socio/MiRutina'), 'MiRutina')
const Asistencias = perezoso(() => import('./pages/admin/Asistencias'), 'Asistencias')
const Dispositivos = perezoso(() => import('./pages/admin/Dispositivos'), 'Dispositivos')
const ProfesorInicio = perezoso(() => import('./pages/profesor/Inicio'), 'ProfesorInicio')
const MiQr = perezoso(() => import('./pages/socio/MiQr'), 'MiQr')
const MisAsistencias = perezoso(() => import('./pages/socio/MisAsistencias'), 'MisAsistencias')
const Evolucion = perezoso(() => import('./pages/socio/Evolucion'), 'Evolucion')
const Notificaciones = perezoso(() => import('./pages/Notificaciones'), 'Notificaciones')
const Historial = perezoso(() => import('./pages/admin/Historial'), 'Historial')
const Gastos = perezoso(() => import('./pages/admin/Gastos'), 'Gastos')
const Riesgo = perezoso(() => import('./pages/admin/Riesgo'), 'Riesgo')
const Gamificacion = perezoso(() => import('./pages/admin/Gamificacion'), 'Gamificacion')
const Equipamiento = perezoso(() => import('./pages/admin/Equipamiento'), 'Equipamiento')
const EquipoFicha = perezoso(() => import('./pages/admin/EquipoFicha'), 'EquipoFicha')
const Equipos = perezoso(() => import('./pages/profesor/Equipos'), 'Equipos')
const Logros = perezoso(() => import('./pages/socio/Logros'), 'Logros')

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
          <Route path="/kiosco" element={<Suspense fallback={<Cargando />}><Kiosco /></Suspense>} />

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
              <Route path="profesores" element={<Profesores />} />
              <Route path="horarios" element={<Horarios />} />
              <Route path="ejercicios" element={<Ejercicios />} />
              <Route path="rutinas/:id" element={<RutinaEditor />} />
              <Route path="planes" element={<Planes />} />
              <Route path="historial" element={<Historial />} />
              <Route path="gastos" element={<Gastos />} />
              <Route path="riesgo" element={<Riesgo />} />
              <Route path="gamificacion" element={<Gamificacion />} />
              <Route path="equipamiento" element={<Equipamiento />} />
              <Route path="equipamiento/:id" element={<EquipoFicha />} />
              <Route path="notificaciones" element={<Notificaciones />} />
              <Route path="cuenta" element={<MiCuenta />} />
            </Route>
          </Route>

          <Route element={<RequireRole rol="Profesor" />}>
            <Route path="/profesor" element={<ProfesorLayout />}>
              <Route index element={<ProfesorInicio />} />
              <Route path="alumnos" element={<Alumnos />} />
              <Route path="alumnos/:id" element={<AlumnoFicha />} />
              <Route path="rutinas/nueva" element={<RutinaEditor />} />
              <Route path="equipos" element={<Equipos />} />
              <Route path="rutinas/:id" element={<RutinaEditor />} />
              <Route path="ejercicios" element={<Ejercicios />} />
              <Route path="horarios" element={<Horarios />} />
              <Route path="notificaciones" element={<Notificaciones />} />
              <Route path="cuenta" element={<MiCuenta />} />
            </Route>
          </Route>

          <Route element={<RequireRole rol="Socio" />}>
            <Route path="/socio" element={<SocioLayout />}>
              <Route index element={<SocioInicio />} />
              <Route path="qr" element={<MiQr />} />
              <Route path="rutina" element={<MiRutina />} />
              <Route path="entrenar/:diaId" element={<Entrenar />} />
              <Route path="progreso" element={<MiProgreso />} />
              <Route path="asistencias" element={<MisAsistencias />} />
              <Route path="evolucion" element={<Evolucion />} />
              <Route path="logros" element={<Logros />} />
              <Route path="pagos" element={<MisPagos />} />
              <Route path="datos" element={<MisDatos />} />
              <Route path="notificaciones" element={<Notificaciones />} />
            </Route>
          </Route>

          <Route path="*" element={<Raiz />} />
        </Routes>
      </BrowserRouter>
    </AuthProvider>
    </TemaProvider>
  )
}
