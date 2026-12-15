import { api } from './client'
import type { DashboardSocio, Evolucion, FechaISO, Foto, GuardarMedicion, Medicion, Objetivos, PoseFoto } from './tipos'

function formulario(campos: Record<string, string | Blob | null | undefined>): FormData {
  const fd = new FormData()
  for (const [k, v] of Object.entries(campos)) if (v !== null && v !== undefined && v !== '') fd.append(k, v)
  return fd
}

/** Evolución, fotos y objetivos del socio logueado (datos de salud: solo los suyos). */
export const miEvolucionApi = {
  dashboard: () => api.get<DashboardSocio>('/mi/dashboard'),
  evolucion: () => api.get<Evolucion>('/mi/evolucion'),
  guardarMedicion: (m: GuardarMedicion) => api.post<Medicion>('/mi/mediciones', m),
  editarMedicion: (id: number, m: GuardarMedicion) => api.put<Medicion>(`/mi/mediciones/${id}`, m),
  borrarMedicion: (id: number) => api.del(`/mi/mediciones/${id}`),

  fotos: () => api.get<Foto[]>('/mi/fotos'),
  subirFoto: (archivo: File, pose: PoseFoto, fecha: FechaISO) => api.subir<Foto>('/mi/fotos', formulario({ archivo, pose, fecha })),
  rutaFoto: (id: number, miniatura = false) => `/mi/fotos/${id}/archivo${miniatura ? '?miniatura=true' : ''}`,
  borrarFoto: (id: number) => api.del(`/mi/fotos/${id}`),
  privacidad: () => api.get<{ compartirFotosConProfesores: boolean }>('/mi/privacidad'),
  guardarPrivacidad: (compartirFotosConProfesores: boolean) =>
    api.put<{ compartirFotosConProfesores: boolean }>('/mi/privacidad', { compartirFotosConProfesores }),

  objetivos: () => api.get<Objetivos>('/mi/objetivos'),
  guardarObjetivos: (pesoMeta: number | null, diasPorSemana: number | null) => api.put<Objetivos>('/mi/objetivos', { pesoMeta, diasPorSemana }),
}

/** Fotos de un alumno que las compartió con su profesor. */
export const fotosAlumnoApi = {
  listar: (socioId: number) => api.get<Foto[]>(`/alumnos/${socioId}/fotos`),
  ruta: (socioId: number, fotoId: number, miniatura = false) =>
    `/alumnos/${socioId}/fotos/${fotoId}/archivo${miniatura ? '?miniatura=true' : ''}`,
}
