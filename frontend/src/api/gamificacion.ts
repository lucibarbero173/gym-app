import { api, qs } from './client'
import type {
  Canje,
  CumplidoDesafio,
  Desafio,
  DesafioSocio,
  EstadoCanje,
  GamificacionSocio,
  GuardarDesafio,
  GuardarMedalla,
  GuardarPremio,
  Medalla,
  MedallaProgreso,
  MovimientoPuntos,
  Pagina,
  Premio,
  Ranking,
  ResumenGamificacion,
} from './tipos'

/** Lo del socio autenticado (el socio sale del token). */
export const misLogrosApi = {
  resumen: () => api.get<ResumenGamificacion>('/mi/logros'),
  medallas: () => api.get<MedallaProgreso[]>('/mi/logros/medallas'),
  ranking: (mes?: string) => api.get<Ranking>('/mi/logros/ranking' + qs({ mes })),
  participar: (ocultar: boolean) => api.put<Ranking>('/mi/logros/ranking', { ocultar }),
  desafios: () => api.get<DesafioSocio[]>('/mi/logros/desafios'),
  movimientos: (pagina: number) => api.get<Pagina<MovimientoPuntos>>('/mi/logros/movimientos' + qs({ pagina, tamanio: 20 })),
  premios: () => api.get<{ saldo: number; premios: Premio[] }>('/mi/logros/premios'),
  canjes: () => api.get<Canje[]>('/mi/logros/canjes'),
  pedirCanje: (premioId: number) => api.post<Canje>('/mi/logros/canjes', { premioId }),
  cancelarCanje: (id: number) => api.post<Canje>(`/mi/logros/canjes/${id}/cancelar`),
}

/** Configuración y canjes (administración). */
export const gamificacionApi = {
  ranking: (mes?: string) => api.get<Ranking>('/gamificacion/ranking' + qs({ mes })),
  medallas: () => api.get<Medalla[]>('/gamificacion/medallas'),
  crearMedalla: (m: GuardarMedalla) => api.post<Medalla>('/gamificacion/medallas', m),
  editarMedalla: (id: number, m: GuardarMedalla) => api.put<Medalla>(`/gamificacion/medallas/${id}`, m),
  desafios: () => api.get<Desafio[]>('/gamificacion/desafios'),
  crearDesafio: (d: GuardarDesafio) => api.post<Desafio>('/gamificacion/desafios', d),
  editarDesafio: (id: number, d: GuardarDesafio) => api.put<Desafio>(`/gamificacion/desafios/${id}`, d),
  cumplidos: (id: number) => api.get<CumplidoDesafio[]>(`/gamificacion/desafios/${id}/cumplidos`),
  premios: () => api.get<Premio[]>('/gamificacion/premios'),
  crearPremio: (p: GuardarPremio) => api.post<Premio>('/gamificacion/premios', p),
  editarPremio: (id: number, p: GuardarPremio) => api.put<Premio>(`/gamificacion/premios/${id}`, p),
  canjes: (estado?: EstadoCanje) => api.get<Canje[]>('/gamificacion/canjes' + qs({ estado })),
  entregar: (id: number) => api.post<Canje>(`/gamificacion/canjes/${id}/entregar`),
  cancelar: (id: number, motivo: string) => api.post<Canje>(`/gamificacion/canjes/${id}/cancelar`, { motivo }),
  deSocio: (socioId: number) => api.get<GamificacionSocio>(`/socios/${socioId}/logros`),
  deAlumno: (socioId: number) => api.get<GamificacionSocio>(`/alumnos/${socioId}/logros`),
}
