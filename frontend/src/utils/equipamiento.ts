import type { CategoriaEquipo, EstadoEquipo, EstadoFalla, GravedadFalla } from '../api/tipos'

type Tono = 'ok' | 'aviso' | 'error' | 'neutro' | 'info'

export const categoriasEquipo: CategoriaEquipo[] = ['Cardio', 'Fuerza', 'PesoLibre', 'Accesorios', 'Otros']
export const textoCategoria: Record<CategoriaEquipo, string> = {
  Cardio: 'Cardio',
  Fuerza: 'Fuerza',
  PesoLibre: 'Peso libre',
  Accesorios: 'Accesorios',
  Otros: 'Otros',
}

export const textoEstadoEquipo: Record<EstadoEquipo, string> = {
  Operativa: 'Operativa',
  ConFalla: 'Con falla',
  FueraDeServicio: 'Fuera de servicio',
  DadaDeBaja: 'Dada de baja',
}
export const tonoEstadoEquipo: Record<EstadoEquipo, Tono> = { Operativa: 'ok', ConFalla: 'aviso', FueraDeServicio: 'error', DadaDeBaja: 'neutro' }

export const textoEstadoFalla: Record<EstadoFalla, string> = { Reportada: 'Reportada', EnReparacion: 'En reparación', Resuelta: 'Resuelta' }
export const tonoEstadoFalla: Record<EstadoFalla, Tono> = { Reportada: 'aviso', EnReparacion: 'info', Resuelta: 'ok' }

export const textoGravedad: Record<GravedadFalla, string> = { Leve: 'Se puede usar con cuidado', Grave: 'No se puede usar' }

/** "FitLine T-800" (lo que haya cargado). */
export const marcaModelo = (e: { marca: string | null; modelo: string | null }) => [e.marca, e.modelo].filter(Boolean).join(' ')

/** Cuánto falta para una tarea de mantenimiento. */
export function vencimientoTarea(dias: number): { texto: string; tono: Tono } {
  if (dias < 0) return { texto: `Vencida hace ${-dias} ${dias === -1 ? 'día' : 'días'}`, tono: 'error' }
  if (dias === 0) return { texto: 'Vence hoy', tono: 'aviso' }
  return { texto: `En ${dias} ${dias === 1 ? 'día' : 'días'}`, tono: dias <= 7 ? 'aviso' : 'neutro' }
}
