import { api } from './client'
import type { ContactoEmergencia, Membresia, Pago, SocioDetalle } from './tipos'

/** Endpoints del socio logueado: siempre devuelven solo sus propios datos. */
export const miApi = {
  perfil: () => api.get<SocioDetalle>('/mi/perfil'),
  editarPerfil: (telefono: string | null, contactoEmergencia: ContactoEmergencia) =>
    api.put<SocioDetalle>('/mi/perfil', { telefono, contactoEmergencia }),
  membresias: () => api.get<Membresia[]>('/mi/membresias'),
  pagos: () => api.get<Pago[]>('/mi/pagos'),
  reenviarConfirmacion: () => api.post<void>('/mi/reenviar-confirmacion'),
}
