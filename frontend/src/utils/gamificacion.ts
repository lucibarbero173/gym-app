import { Award, CalendarCheck, CalendarHeart, Dumbbell, Flame, Footprints, Gift, Target, Trophy, Undo2, type LucideIcon } from 'lucide-react'
import type { EstadoCanje, EstadoDesafio, TipoDesafio, TipoMedalla, TipoMovimientoPuntos } from '../api/tipos'

export const iconoMedalla: Record<TipoMedalla, LucideIcon> = {
  AsistenciasMes: CalendarCheck,
  RachaSemanas: Flame,
  VisitasTotales: Footprints,
  MetasPeso: Target,
  Antiguedad: CalendarHeart,
}

export const textoTipoMedalla: Record<TipoMedalla, string> = {
  AsistenciasMes: 'Días en un mes',
  RachaSemanas: 'Semanas seguidas',
  VisitasTotales: 'Visitas en total',
  MetasPeso: 'Metas de peso',
  Antiguedad: 'Meses de antigüedad',
}

/** Unidad del umbral, para "7 de 12 días". */
export const unidadMedalla: Record<TipoMedalla, [string, string]> = {
  AsistenciasMes: ['día', 'días'],
  RachaSemanas: ['semana', 'semanas'],
  VisitasTotales: ['visita', 'visitas'],
  MetasPeso: ['meta', 'metas'],
  Antiguedad: ['mes', 'meses'],
}

export const unidad = (n: number, [uno, varios]: [string, string]) => `${n} ${n === 1 ? uno : varios}`

export const textoTipoDesafio: Record<TipoDesafio, [string, string]> = {
  Visitas: ['visita', 'visitas'],
  Entrenamientos: ['entrenamiento', 'entrenamientos'],
}

export const textoEstadoDesafio: Record<EstadoDesafio, string> = {
  Proximo: 'Próximo',
  EnCurso: 'En curso',
  Terminado: 'Terminado',
}

export const tonoEstadoCanje: Record<EstadoCanje, 'aviso' | 'ok' | 'neutro'> = {
  Pendiente: 'aviso',
  Entregado: 'ok',
  Cancelado: 'neutro',
}

export const iconoMovimiento: Record<TipoMovimientoPuntos, LucideIcon> = {
  Asistencia: Footprints,
  Entrenamiento: Dumbbell,
  Medalla: Award,
  Desafio: Trophy,
  Canje: Gift,
  CanjeDevuelto: Undo2,
}

export const puntosTexto = (n: number) => `${n.toLocaleString('es-AR')} ${Math.abs(n) === 1 ? 'punto' : 'puntos'}`
