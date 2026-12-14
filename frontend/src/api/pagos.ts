import { api, qs } from './client'
import type { EstadoPago, FechaISO, ListadoPagos, MedioPago, Pago } from './tipos'

export const pagosApi = {
  listar: (f: { desde?: FechaISO; hasta?: FechaISO; medio?: MedioPago | ''; estado?: EstadoPago | '' }) =>
    api.get<ListadoPagos>('/pagos' + qs(f)),
  confirmar: (id: number) => api.patch<Pago>(`/pagos/${id}/confirmar`),
  anular: (id: number, motivo: string) => api.patch<Pago>(`/pagos/${id}/anular`, { motivo }),
}
