import { api, apiDispositivo, qs } from './client'
import type { Asistencia, Concurrencia, Dispositivo, DispositivoCreado, FechaISO, IntentoAcceso, Ocupacion, Pagina, ResultadoAcceso } from './tipos'

export const accesoApi = {
  ocupacion: () => api.get<Ocupacion>('/acceso/ocupacion'),
  manual: (socioId: number, motivo: string) => api.post<ResultadoAcceso>(`/acceso/manual/${socioId}`, { motivo }),
  dni: (dni: string) => api.post<ResultadoAcceso>('/acceso/dni', { dni }),
}

/** Lo que usa el kiosco/lector, autenticado con su token de dispositivo (sin usuario). */
export const kioscoApi = (token: string) => {
  const a = apiDispositivo(token)
  return {
    yo: () => a.get<{ nombre: string }>('/kiosco/yo'),
    qr: (codigo: string) => a.post<ResultadoAcceso>('/acceso/qr', { token: codigo }),
    dni: (dni: string) => a.post<ResultadoAcceso>('/acceso/dni', { dni }),
    ocupacion: () => a.get<Ocupacion>('/acceso/ocupacion'),
  }
}

export const asistenciasApi = {
  adentro: () => api.get<Asistencia[]>('/asistencias/adentro'),
  listar: (f: { desde?: FechaISO; hasta?: FechaISO; pagina?: number }) => api.get<Pagina<Asistencia>>('/asistencias' + qs(f)),
  salida: (id: number) => api.post<Asistencia>(`/asistencias/${id}/salida`),
  rechazos: (f: { desde?: FechaISO; hasta?: FechaISO }) => api.get<IntentoAcceso[]>('/asistencias/rechazos' + qs(f)),
  concurrencia: (semanas = 4) => api.get<Concurrencia>('/asistencias/concurrencia' + qs({ semanas })),
}

export const dispositivosApi = {
  listar: () => api.get<Dispositivo[]>('/dispositivos'),
  crear: (nombre: string) => api.post<DispositivoCreado>('/dispositivos', { nombre }),
  regenerar: (id: number) => api.post<DispositivoCreado>(`/dispositivos/${id}/regenerar`),
  cambiarActivo: (id: number, activo: boolean) => api.patch<Dispositivo>(`/dispositivos/${id}/activo`, { activo }),
}
