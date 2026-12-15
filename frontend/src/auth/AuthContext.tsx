import { useCallback, useEffect, useMemo, useState, type ReactNode } from 'react'
import { claveSesion, onSesionExpirada } from '../api/client'
import { authApi } from '../api/auth'
import type { Usuario } from '../api/tipos'
import { AuthContext } from './useAuth'

interface Sesion {
  token: string
  expiraUtc: string
  usuario: Usuario
}

function leerSesion(): Sesion | null {
  try {
    const raw = localStorage.getItem(claveSesion)
    if (!raw) return null
    const sesion = JSON.parse(raw) as Sesion
    if (new Date(sesion.expiraUtc).getTime() <= Date.now()) {
      localStorage.removeItem(claveSesion)
      return null
    }
    return sesion
  } catch {
    return null
  }
}

export function AuthProvider({ children }: { children: ReactNode }) {
  const [sesion, setSesion] = useState<Sesion | null>(leerSesion)

  const guardar = useCallback((s: Sesion | null) => {
    if (s) localStorage.setItem(claveSesion, JSON.stringify(s))
    else localStorage.removeItem(claveSesion)
    setSesion(s)
  }, [])

  const logout = useCallback(() => guardar(null), [guardar])

  useEffect(() => onSesionExpirada(logout), [logout])

  // Cierra la sesión cuando vence el token, aunque la pantalla quede abierta.
  useEffect(() => {
    if (!sesion) return
    const ms = new Date(sesion.expiraUtc).getTime() - Date.now()
    const t = setTimeout(logout, Math.max(0, Math.min(ms, 2 ** 31 - 1)))
    return () => clearTimeout(t)
  }, [sesion, logout])

  const login = useCallback(
    async (email: string, password: string) => {
      const r = await authApi.login(email, password)
      guardar({ token: r.token, expiraUtc: r.expiraUtc, usuario: r.usuario })
      return r.usuario
    },
    [guardar],
  )

  const refrescar = useCallback(async () => {
    if (!sesion) return
    const usuario = await authApi.me()
    guardar({ ...sesion, usuario })
  }, [sesion, guardar])

  // Al abrir la app se actualizan los datos guardados: el plan del socio o la versión del gimnasio pueden haber cambiado.
  useEffect(() => {
    const guardada = leerSesion()
    if (!guardada) return
    authApi.me().then(
      (usuario) => {
        if (leerSesion()?.token === guardada.token) guardar({ ...guardada, usuario })
      },
      () => {
        /* sin conexión: sigue con lo guardado; si el token no sirve, el cliente cierra la sesión */
      },
    )
  }, [guardar])

  const value = useMemo(
    () => ({ usuario: sesion?.usuario ?? null, login, logout, refrescar }),
    [sesion, login, logout, refrescar],
  )
  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}
