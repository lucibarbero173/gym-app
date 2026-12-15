import type { EstadoPago, EstadoSocio, MedioPago, SituacionCuota, DiaSemana, EstadoRutina, GrupoMuscular, ObjetivoRutina, CampoMedida, SituacionApto, EstadoCertificado, PoseFoto } from '../api/tipos'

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

// ---------- Fase 3: entrenamiento ----------

export const diasSemana: DiaSemana[] = ['Lunes', 'Martes', 'Miercoles', 'Jueves', 'Viernes', 'Sabado', 'Domingo']
export const textoDia: Record<DiaSemana, string> = {
  Lunes: 'Lunes', Martes: 'Martes', Miercoles: 'Miércoles', Jueves: 'Jueves', Viernes: 'Viernes', Sabado: 'Sábado', Domingo: 'Domingo',
}
export const diaCorto: Record<DiaSemana, string> = {
  Lunes: 'Lu', Martes: 'Ma', Miercoles: 'Mi', Jueves: 'Ju', Viernes: 'Vi', Sabado: 'Sá', Domingo: 'Do',
}
/** Día de la semana de hoy, en la convención de la API (lunes primero). */
export function diaDeHoy(): DiaSemana {
  return diasSemana[(new Date().getDay() + 6) % 7]
}

export const gruposMusculares: GrupoMuscular[] = ['Pecho', 'Espalda', 'Hombros', 'Biceps', 'Triceps', 'Piernas', 'Gluteos', 'Abdomen', 'Cardio', 'CuerpoCompleto']
export const textoGrupo: Record<GrupoMuscular, string> = {
  Pecho: 'Pecho', Espalda: 'Espalda', Hombros: 'Hombros', Biceps: 'Bíceps', Triceps: 'Tríceps', Piernas: 'Piernas',
  Gluteos: 'Glúteos', Abdomen: 'Abdomen', Cardio: 'Cardio', CuerpoCompleto: 'Cuerpo completo',
}

export const objetivos: ObjetivoRutina[] = ['Hipertrofia', 'Fuerza', 'BajarDePeso', 'Resistencia', 'General']
export const textoObjetivo: Record<ObjetivoRutina, string> = {
  Hipertrofia: 'Hipertrofia', Fuerza: 'Fuerza', BajarDePeso: 'Bajar de peso', Resistencia: 'Resistencia', General: 'Acondicionamiento general',
}
export const tonoEstadoRutina: Record<EstadoRutina, Tono> = { Activa: 'ok', Borrador: 'info', Finalizada: 'neutro' }

/** "08:00:00" → "08:00" */
export const hora = (h: string) => h.slice(0, 5)

/** 90 → "1:30 min", 45 → "45 s" */
export function textoSegundos(s: number | null): string {
  if (s === null) return '—'
  if (s < 60) return `${s} s`
  const m = Math.floor(s / 60)
  const r = s % 60
  return r ? `${m}:${String(r).padStart(2, '0')} min` : `${m} min`
}

export const kg = (n: number | null) => (n === null ? '—' : `${n.toLocaleString('es-AR', { maximumFractionDigits: 2 })} kg`)

/** Repeticiones de una prescripción: "10", "8–12" o "40 s". */
export function textoReps(p: { repeticionesMin: number | null; repeticionesMax: number | null; segundos: number | null }): string {
  if (p.segundos !== null) return textoSegundos(p.segundos)
  if (p.repeticionesMax !== null && p.repeticionesMax !== p.repeticionesMin) return `${p.repeticionesMin}–${p.repeticionesMax}`
  return String(p.repeticionesMin ?? '—')
}

/** "4 × 8–12" */
export const esquema = (p: { series: number; repeticionesMin: number | null; repeticionesMax: number | null; segundos: number | null }) =>
  `${p.series} × ${textoReps(p)}`

/** Link de YouTube "watch" o "youtu.be" → link para incrustar (null si no es de YouTube). */
export function youtubeEmbed(url: string | null): string | null {
  if (!url) return null
  try {
    const u = new URL(url)
    let id: string | null = null
    if (u.hostname.endsWith('youtu.be')) id = u.pathname.slice(1)
    else if (u.hostname.includes('youtube.com')) id = u.searchParams.get('v') ?? u.pathname.match(/\/(?:shorts|embed)\/([\w-]+)/)?.[1] ?? null
    return id && /^[\w-]{6,}$/.test(id) ? `https://www.youtube-nocookie.com/embed/${id}` : null
  } catch {
    return null
  }
}

// ---------- Fase 4: evolución y aptitud física ----------

export const camposMedida: CampoMedida[] = ['peso', 'cintura', 'cadera', 'pecho', 'brazo', 'pierna']
export const textoCampo: Record<CampoMedida, string> = {
  peso: 'Peso', cintura: 'Cintura', cadera: 'Cadera', pecho: 'Pecho', brazo: 'Brazo', pierna: 'Pierna',
}
export const unidadCampo = (c: CampoMedida) => (c === 'peso' ? 'kg' : 'cm')

/** 82,5 kg · 94 cm */
export const medida = (c: CampoMedida, v: number | null) =>
  v === null ? '—' : `${v.toLocaleString('es-AR', { maximumFractionDigits: 1 })} ${unidadCampo(c)}`

/** Diferencia con signo: +0,4 / −1,2 (signo menos tipográfico). */
export const diferencia = (v: number) =>
  `${v > 0 ? '+' : v < 0 ? '−' : ''}${Math.abs(v).toLocaleString('es-AR', { maximumFractionDigits: 1 })}`

export const textoApto: Record<SituacionApto, string> = { SinCargar: 'Sin cargar', Vigente: 'Vigente', PorVencer: 'Por vencer', Vencido: 'Vencido' }
export const tonoApto: Record<SituacionApto, Tono> = { SinCargar: 'neutro', Vigente: 'ok', PorVencer: 'aviso', Vencido: 'error' }
export const textoCertificado: Record<EstadoCertificado, string> = { Pendiente: 'Pendiente de revisión', Aprobado: 'Aprobado', Rechazado: 'Rechazado' }
export const tonoCertificado: Record<EstadoCertificado, Tono> = { Pendiente: 'info', Aprobado: 'ok', Rechazado: 'error' }

export const poses: PoseFoto[] = ['Frente', 'Perfil', 'Espalda']

/** "dic 2026" */
export function nombreMes(anio: number, mes: number): string {
  return new Date(anio, mes - 1, 1).toLocaleDateString('es-AR', { month: 'short', year: 'numeric' }).replace('.', '')
}

/** "14/12" a partir de 2026-12-14 */
export function fechaCorta(iso: string): string {
  const [, m, d] = iso.split('-')
  return `${d}/${m}`
}

// ---------- Fase 5: historial ----------

const nombresEntidad: Record<string, string> = {
  Socio: 'Socio',
  Membresia: 'Membresía',
  Pago: 'Pago',
  Plan: 'Plan',
  Usuario: 'Sesión',
  Asistencia: 'Asistencia',
  CertificadoAptitud: 'Apto físico',
  Dispositivo: 'Lector',
  Profesor: 'Profesor',
  Rutina: 'Rutina',
  Gasto: 'Gasto',
  Equipo: 'Equipo',
  FallaEquipo: 'Falla de equipo',
  TareaMantenimiento: 'Mantenimiento',
}

const nombresAccion: Record<string, string> = {
  Alta: 'Alta',
  Edicion: 'Edición',
  EdicionPropia: 'Editó sus datos',
  CambioEstado: 'Cambio de estado',
  Baja: 'Baja',
  Reactivacion: 'Reactivación',
  Anulacion: 'Anulación',
  Confirmacion: 'Confirmación',
  Cancelacion: 'Cancelación',
  IngresoManual: 'Ingreso manual',
  Ingreso: 'Inicio de sesión',
  AptoFisico: 'Apto físico',
  CertificadoSubido: 'Subió certificado',
  Rechazo: 'Rechazo',
  Activacion: 'Activación',
  Desactivacion: 'Desactivación',
  Finalizacion: 'Finalización',
  Descarte: 'Descarte',
  Reasignacion: 'Reasignación',
  RegenerarToken: 'Nuevo código',
  Resolucion: 'Resolución',
}

export const textoEntidad = (e: string) => nombresEntidad[e] ?? e
export const textoAccion = (a: string) => nombresAccion[a] ?? a.replace(/([a-z])([A-Z])/g, '$1 $2')
