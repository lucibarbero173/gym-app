import { api, qs } from './client'
import type { Actividad } from './tipos'

type GuardarActividad = Pick<Actividad, 'nombre' | 'usaRutinas'>

/** Solo en la versión con actividades. */
export const actividadesApi = {
  listar: (incluirInactivas = false) => api.get<Actividad[]>('/actividades' + qs({ incluirInactivas })),
  crear: (datos: GuardarActividad) => api.post<Actividad>('/actividades', datos),
  editar: (id: number, datos: GuardarActividad) => api.put<Actividad>(`/actividades/${id}`, datos),
  cambiarActiva: (id: number, activo: boolean) => api.patch<Actividad>(`/actividades/${id}/activo`, { activo }),
}
