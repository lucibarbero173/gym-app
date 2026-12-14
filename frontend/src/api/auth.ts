import { api } from './client'
import type { LoginResponse, Usuario } from './tipos'

export const authApi = {
  login: (email: string, password: string) => api.post<LoginResponse>('/auth/login', { email, password }),
  me: () => api.get<Usuario>('/auth/me'),
  cambiarPassword: (passwordActual: string, passwordNueva: string) =>
    api.post<void>('/auth/cambiar-password', { passwordActual, passwordNueva }),
  confirmarEmail: (usuarioId: string, token: string) => api.post<void>('/auth/confirmar-email', { usuarioId, token }),
  olvidePassword: (email: string) => api.post<void>('/auth/olvide-password', { email }),
  restablecerPassword: (email: string, token: string, passwordNueva: string) =>
    api.post<void>('/auth/restablecer-password', { email, token, passwordNueva }),
}
