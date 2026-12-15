import { Bell, Cake, CalendarClock, FileCheck2, FileWarning, FileX2, Gift, ListChecks, Medal, PackageCheck, PackageX, Trophy, TrendingUp, UserX, Wallet, Wrench, type LucideIcon } from 'lucide-react'
import type { TipoNotificacion } from '../api/tipos'

const EVENTO = 'notificaciones-cambiaron'

/** Avisa a la campanita que cambió algo (por ejemplo, se marcaron como leídas en la página). */
export function avisarCambioNotificaciones() {
  window.dispatchEvent(new Event(EVENTO))
}

export function escucharCambioNotificaciones(fn: () => void) {
  window.addEventListener(EVENTO, fn)
  return () => window.removeEventListener(EVENTO, fn)
}

const iconos: Record<TipoNotificacion, LucideIcon> = {
  CuotaPorVencer: CalendarClock,
  RecordatorioPago: Wallet,
  SinVenir: UserX,
  AptoPorVencer: FileWarning,
  Cumpleanios: Cake,
  SubirCarga: TrendingUp,
  AptoParaRevisar: FileCheck2,
  AptoAprobado: FileCheck2,
  AptoRechazado: FileX2,
  Resumen: ListChecks,
  MedallaGanada: Medal,
  DesafioCumplido: Trophy,
  CanjePedido: Gift,
  CanjeEntregado: PackageCheck,
  CanjeCancelado: PackageX,
  FallaReportada: Wrench,
}

export const iconoNotificacion = (tipo: TipoNotificacion): LucideIcon => iconos[tipo] ?? Bell

/** "hace 5 min", "hace 3 h", "ayer", "12/12". */
export function haceCuanto(isoUtc: string, ahora: number): string {
  const min = Math.max(0, Math.round((ahora - Date.parse(isoUtc)) / 60000))
  if (min < 1) return 'recién'
  if (min < 60) return `hace ${min} min`
  const h = Math.round(min / 60)
  if (h < 24) return `hace ${h} h`
  const d = Math.round(h / 24)
  if (d === 1) return 'ayer'
  if (d < 7) return `hace ${d} días`
  return new Date(isoUtc).toLocaleDateString('es-AR', { day: '2-digit', month: '2-digit' })
}
