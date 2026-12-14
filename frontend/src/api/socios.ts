import { api, qs } from './client'
import type { Asistencia, EvaluacionAcceso, FechaISO, CrearMembresia, EstadoSocio, GuardarSocio, Membresia, Pago, Pagina, SocioDetalle, SocioListado } from './tipos'

export const sociosApi = {
  listar: (params: { busqueda?: string; estado?: EstadoSocio | ''; pagina?: number; tamanioPagina?: number }) =>
    api.get<Pagina<SocioListado>>('/socios' + qs(params)),
  obtener: (id: number) => api.get<SocioDetalle>(`/socios/${id}`),
  crear: (datos: GuardarSocio) => api.post<SocioDetalle>('/socios', datos),
  editar: (id: number, datos: GuardarSocio) => api.put<SocioDetalle>(`/socios/${id}`, datos),
  cambiarEstado: (id: number, estado: EstadoSocio, motivo: string | null) =>
    api.patch<SocioDetalle>(`/socios/${id}/estado`, { estado, motivo }),
  reenviarConfirmacion: (id: number) => api.post<void>(`/socios/${id}/reenviar-confirmacion`),
  membresias: (id: number) => api.get<Membresia[]>(`/socios/${id}/membresias`),
  cambiarApto: (id: number, vencimiento: FechaISO | null) => api.put<SocioDetalle>(`/socios/${id}/apto`, { vencimiento }),
  asistencias: (id: number, pagina = 1) => api.get<Pagina<Asistencia>>(`/socios/${id}/asistencias?pagina=${pagina}`),
  acceso: (id: number) => api.get<EvaluacionAcceso>(`/socios/${id}/acceso`),
  pagos: (id: number) => api.get<Pago[]>(`/socios/${id}/pagos`),
  crearMembresia: (id: number, datos: CrearMembresia) => api.post<Membresia>(`/socios/${id}/membresias`, datos),
}
