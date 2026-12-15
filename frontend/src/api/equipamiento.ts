import { api, qs } from './client'
import type {
  Equipo,
  EquipoDetalle,
  EquipoSala,
  Falla,
  GravedadFalla,
  GuardarEquipo,
  GuardarTarea,
  MedioPago,
  RegistrarMantenimiento,
  ResolverFalla,
  ResumenEquipamiento,
  TareaMantenimiento,
} from './tipos'

function formularioFoto(archivo: File) {
  const fd = new FormData()
  fd.append('archivo', archivo)
  return fd
}

export const equipamientoApi = {
  // Personal (admin y profesores)
  sala: () => api.get<EquipoSala[]>('/equipamiento/sala'),
  reportarFalla: (equipoId: number, descripcion: string, gravedad: GravedadFalla) =>
    api.post<{ id: number }>(`/equipamiento/${equipoId}/fallas`, { descripcion, gravedad }),
  subirFotoFalla: (fallaId: number, archivo: File) => api.subir<void>(`/equipamiento/fallas/${fallaId}/foto`, formularioFoto(archivo)),

  // Administración
  listar: (incluirBajas = false) => api.get<Equipo[]>('/equipamiento' + qs({ incluirBajas })),
  resumen: () => api.get<ResumenEquipamiento>('/equipamiento/resumen'),
  obtener: (id: number) => api.get<EquipoDetalle>(`/equipamiento/${id}`),
  crear: (equipo: GuardarEquipo, cargarEnGastos: boolean, medioPago: MedioPago | null) =>
    api.post<EquipoDetalle>('/equipamiento', { equipo, cargarEnGastos, medioPago }),
  editar: (id: number, equipo: GuardarEquipo) => api.put<EquipoDetalle>(`/equipamiento/${id}`, equipo),
  darDeBaja: (id: number, motivo: string) => api.put<EquipoDetalle>(`/equipamiento/${id}/baja`, { motivo }),
  reactivar: (id: number) => api.put<EquipoDetalle>(`/equipamiento/${id}/reactivar`, {}),
  subirFoto: (id: number, archivo: File) => api.subir<void>(`/equipamiento/${id}/foto`, formularioFoto(archivo)),
  rutaFoto: (id: number) => `/equipamiento/${id}/foto`,
  fallas: (abiertas: boolean) => api.get<Falla[]>('/equipamiento/fallas' + qs({ abiertas })),
  rutaFotoFalla: (id: number) => `/equipamiento/fallas/${id}/foto`,
  iniciarReparacion: (fallaId: number, tecnico: string | null) => api.put<Falla>(`/equipamiento/fallas/${fallaId}/reparacion`, { tecnico }),
  resolver: (fallaId: number, datos: ResolverFalla) => api.put<Falla>(`/equipamiento/fallas/${fallaId}/resolver`, datos),
  tareas: () => api.get<TareaMantenimiento[]>('/equipamiento/tareas'),
  crearTarea: (equipoId: number, t: GuardarTarea) => api.post<TareaMantenimiento>(`/equipamiento/${equipoId}/tareas`, t),
  editarTarea: (tareaId: number, t: GuardarTarea) => api.put<TareaMantenimiento>(`/equipamiento/tareas/${tareaId}`, t),
  registrarMantenimiento: (tareaId: number, datos: RegistrarMantenimiento) =>
    api.post<TareaMantenimiento>(`/equipamiento/tareas/${tareaId}/realizado`, datos),
}
