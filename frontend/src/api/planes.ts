import { api, qs } from './client'
import type { GuardarPlan, Plan } from './tipos'

export const planesApi = {
  listar: (incluirInactivos = false) => api.get<Plan[]>('/planes' + qs({ incluirInactivos })),
  crear: (datos: GuardarPlan) => api.post<Plan>('/planes', datos),
  editar: (id: number, datos: GuardarPlan) => api.put<Plan>(`/planes/${id}`, datos),
  cambiarActivo: (id: number, activo: boolean) => api.patch<Plan>(`/planes/${id}/activo`, { activo }),
}
