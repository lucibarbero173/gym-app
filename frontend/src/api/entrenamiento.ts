import { api, qs } from './client'
import type {
  Alumno,
  AlumnoListado,
  Ejercicio,
  EstadoRutina,
  FranjaHorario,
  GrupoMuscular,
  GuardarEjercicio,
  GuardarProfesor,
  GuardarRutina,
  Horario,
  MiRutina,
  Profesor,
  ProgresoEjercicio,
  RegistrarSesion,
  ResultadoSesion,
  ResumenProfesor,
  Rutina,
  RutinaEjercicio,
  RutinaListado,
  Sesion,
} from './tipos'

export const profesoresApi = {
  listar: (incluirInactivos = false) => api.get<Profesor[]>('/profesores' + qs({ incluirInactivos })),
  obtener: (id: number) => api.get<Profesor>(`/profesores/${id}`),
  crear: (datos: GuardarProfesor) => api.post<Profesor>('/profesores', datos),
  editar: (id: number, datos: GuardarProfesor) => api.put<Profesor>(`/profesores/${id}`, datos),
  cambiarActivo: (id: number, activo: boolean) => api.patch<Profesor>(`/profesores/${id}/activo`, { activo }),
  guardarHorarios: (id: number, horarios: Horario[]) => api.put<Profesor>(`/profesores/${id}/horarios`, { horarios }),
  reenviarConfirmacion: (id: number) => api.post<void>(`/profesores/${id}/reenviar-confirmacion`),
  horarios: () => api.get<FranjaHorario[]>('/profesores/horarios'),
}

export const ejerciciosApi = {
  listar: (f: { busqueda?: string; grupo?: GrupoMuscular | ''; incluirInactivos?: boolean } = {}) => api.get<Ejercicio[]>('/ejercicios' + qs(f)),
  crear: (datos: GuardarEjercicio) => api.post<Ejercicio>('/ejercicios', datos),
  editar: (id: number, datos: GuardarEjercicio) => api.put<Ejercicio>(`/ejercicios/${id}`, datos),
  cambiarActivo: (id: number, activo: boolean) => api.patch<Ejercicio>(`/ejercicios/${id}/activo`, { activo }),
}

export const rutinasApi = {
  listar: (f: { socioId?: number; profesorId?: number; estado?: EstadoRutina | ''; mias?: boolean } = {}) =>
    api.get<RutinaListado[]>('/rutinas' + qs(f)),
  obtener: (id: number) => api.get<Rutina>(`/rutinas/${id}`),
  crear: (datos: GuardarRutina) => api.post<Rutina>('/rutinas', datos),
  editar: (id: number, datos: GuardarRutina) => api.put<Rutina>(`/rutinas/${id}`, datos),
  actualizarPeso: (rutinaEjercicioId: number, peso: number) => api.patch<RutinaEjercicio>(`/rutinas/ejercicios/${rutinaEjercicioId}/peso`, { peso }),
  activar: (id: number) => api.post<Rutina>(`/rutinas/${id}/activar`),
  finalizar: (id: number) => api.post<Rutina>(`/rutinas/${id}/finalizar`),
  duplicar: (id: number, socioId: number) => api.post<Rutina>(`/rutinas/${id}/duplicar`, { socioId }),
  reasignar: (id: number, profesorId: number) => api.post<Rutina>(`/rutinas/${id}/reasignar`, { profesorId }),
  progreso: (id: number) => api.get<ProgresoEjercicio[]>(`/rutinas/${id}/progreso`),
}

export const alumnosApi = {
  listar: (f: { busqueda?: string; todos?: boolean } = {}) => api.get<AlumnoListado[]>('/alumnos' + qs(f)),
  obtener: (socioId: number) => api.get<Alumno>(`/alumnos/${socioId}`),
}

/** Lo del profesor logueado. */
export const profesorApi = {
  resumen: () => api.get<ResumenProfesor>('/profesor/resumen'),
  perfil: () => api.get<Profesor>('/profesor/perfil'),
  guardarHorarios: (horarios: Horario[]) => api.put<Profesor>('/profesor/horarios', { horarios }),
}

/** Rutina y entrenamientos del socio logueado. */
export const miEntrenamientoApi = {
  /** undefined si no tiene rutina activa (204). */
  rutina: () => api.get<MiRutina | undefined>('/mi/rutina'),
  registrarSesion: (datos: RegistrarSesion) => api.post<ResultadoSesion>('/mi/sesiones', datos),
  sesiones: () => api.get<Sesion[]>('/mi/sesiones'),
  progreso: () => api.get<ProgresoEjercicio[]>('/mi/progreso'),
}
