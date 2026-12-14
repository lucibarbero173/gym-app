import { api, qs } from './client'
import type { Notificacion, Pagina } from './tipos'

export const notificacionesApi = {
  listar: (p: { pagina?: number; tamanioPagina?: number; soloSinLeer?: boolean } = {}) =>
    api.get<Pagina<Notificacion>>('/notificaciones' + qs(p)),
  cantidad: () => api.get<{ sinLeer: number }>('/notificaciones/cantidad'),
  marcarLeida: (id: number) => api.put<void>(`/notificaciones/${id}/leida`, {}),
  leerTodas: () => api.put<void>('/notificaciones/leer-todas', {}),
}
