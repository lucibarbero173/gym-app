import { api, qs } from './client'
import type { FiltroCuotas, Membresia, Pago, RegistrarPago } from './tipos'

export const membresiasApi = {
  cuotas: (situacion: FiltroCuotas) => api.get<Membresia[]>('/membresias' + qs({ situacion })),
  cancelar: (id: number) => api.patch<Membresia>(`/membresias/${id}/cancelar`),
  pagos: (id: number) => api.get<Pago[]>(`/membresias/${id}/pagos`),
  registrarPago: (id: number, datos: RegistrarPago) => api.post<Pago>(`/membresias/${id}/pagos`, datos),
}
