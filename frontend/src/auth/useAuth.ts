import { createContext, useContext } from 'react'
import type { Rol, Usuario } from '../api/tipos'

export interface AuthContextValue {
  usuario: Usuario | null
  login: (email: string, password: string) => Promise<Usuario>
  logout: () => void
  /** Vuelve a pedir los datos del usuario (por ejemplo, después de confirmar el email). */
  refrescar: () => Promise<void>
}

export const AuthContext = createContext<AuthContextValue | null>(null)

export function useAuth() {
  const ctx = useContext(AuthContext)
  if (!ctx) throw new Error('useAuth debe usarse dentro de AuthProvider')
  return ctx
}

/** Qué versión usa el gimnasio y si a este usuario le corresponde ver las rutinas. */
export function useVersion() {
  const { usuario } = useAuth()
  return { conActividades: usuario?.conActividades === true, usaRutinas: usuario?.usaRutinas !== false }
}

/** Pantalla de inicio de cada rol. */
export function rutaInicio(rol: Rol): string {
  return rol === 'Administrador' ? '/admin' : rol === 'Profesor' ? '/profesor' : '/socio'
}
