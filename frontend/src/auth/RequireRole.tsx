import { Navigate, Outlet, useLocation } from 'react-router'
import type { Rol } from '../api/tipos'
import { rutaInicio, useAuth } from './useAuth'

/** Protege un grupo de rutas: sin sesión va al login; con otro rol, a su propia sección. */
export function RequireRole({ rol }: { rol: Rol }) {
  const { usuario } = useAuth()
  const location = useLocation()

  if (!usuario) return <Navigate to="/login" replace state={{ desde: location.pathname }} />
  if (usuario.rol !== rol) return <Navigate to={rutaInicio(usuario.rol)} replace />
  return <Outlet />
}
