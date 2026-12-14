import { api, qs } from './client'
import type { EvolucionMes, ResumenAdmin } from './tipos'

export const resumenApi = {
  obtener: () => api.get<ResumenAdmin>('/resumen'),
  evolucion: (meses = 6) => api.get<EvolucionMes[]>('/resumen/evolucion' + qs({ meses })),
}
