import { api, qs } from './client'
import type { EjecucionAlertas, FiltrosHistorial, ItemHistorial, Pagina } from './tipos'

export interface FiltroHistorial {
  desde?: string
  hasta?: string
  socioId?: number
  usuarioId?: string
  entidad?: string
  texto?: string
  pagina?: number
  tamanioPagina?: number
}

export const historialApi = {
  listar: (f: FiltroHistorial) => api.get<Pagina<ItemHistorial>>('/historial' + qs({ ...f })),
  filtros: () => api.get<FiltrosHistorial>('/historial/filtros'),
}

export const alertasApi = {
  ejecutar: () => api.post<EjecucionAlertas>('/alertas/ejecutar'),
  ejecuciones: (cantidad = 5) => api.get<EjecucionAlertas[]>('/alertas/ejecuciones' + qs({ cantidad })),
}
