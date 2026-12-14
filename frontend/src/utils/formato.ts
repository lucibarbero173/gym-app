import type { EstadoPago, EstadoSocio, MedioPago, SituacionCuota } from '../api/tipos'

const moneda = new Intl.NumberFormat('es-AR', { style: 'currency', currency: 'ARS', maximumFractionDigits: 2 })

export const pesos = (n: number) => moneda.format(n)

/** "2026-12-18" → "18/12/2026" (sin pasar por Date para no correr el día por zona horaria). */
export function fecha(iso: string | null | undefined): string {
  if (!iso) return '—'
  const [a, m, d] = iso.slice(0, 10).split('-')
  return `${d}/${m}/${a}`
}

/** Instante UTC → fecha y hora locales. */
export function fechaHora(isoUtc: string): string {
  return new Date(isoUtc).toLocaleString('es-AR', { dateStyle: 'short', timeStyle: 'short' })
}

/** Fecha de hoy (local) en formato yyyy-MM-dd. */
export function hoyISO(): string {
  const d = new Date()
  return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`
}

export function primerDiaMesISO(): string {
  return hoyISO().slice(0, 8) + '01'
}

export const textoSituacion: Record<SituacionCuota, string> = {
  Futura: 'Próxima',
  Vigente: 'Vigente',
  PorVencer: 'Por vencer',
  Vencida: 'Vencida',
  Cancelada: 'Cancelada',
}

export const textoMedio: Record<MedioPago, string> = {
  Efectivo: 'Efectivo',
  Transferencia: 'Transferencia',
  Tarjeta: 'Tarjeta',
  MercadoPago: 'Mercado Pago',
}

export const mediosPago: MedioPago[] = ['Efectivo', 'Transferencia', 'Tarjeta', 'MercadoPago']
export const estadosSocio: EstadoSocio[] = ['Activo', 'Suspendido', 'Inactivo']
export const estadosPago: EstadoPago[] = ['Pagado', 'Pendiente', 'Anulado']

type Tono = 'ok' | 'aviso' | 'error' | 'neutro' | 'info'

export const tonoSituacion: Record<SituacionCuota, Tono> = {
  Futura: 'info',
  Vigente: 'ok',
  PorVencer: 'aviso',
  Vencida: 'error',
  Cancelada: 'neutro',
}
export const tonoEstadoSocio: Record<EstadoSocio, Tono> = { Activo: 'ok', Suspendido: 'aviso', Inactivo: 'neutro' }
export const tonoEstadoPago: Record<EstadoPago, Tono> = { Pagado: 'ok', Pendiente: 'aviso', Anulado: 'neutro' }

export function diasTexto(dias: number): string {
  if (dias < 0) return `Venció hace ${-dias} ${-dias === 1 ? 'día' : 'días'}`
  if (dias === 0) return 'Vence hoy'
  return `Vence en ${dias} ${dias === 1 ? 'día' : 'días'}`
}

/** 95 → "1 h 35 min" */
export function duracion(minutos: number | null): string {
  if (minutos === null) return '—'
  const h = Math.floor(minutos / 60)
  const m = minutos % 60
  return h > 0 ? `${h} h${m ? ` ${m} min` : ''}` : `${m} min`
}
