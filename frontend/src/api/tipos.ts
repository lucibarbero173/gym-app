export type Rol = 'Administrador' | 'Profesor' | 'Socio'
export type EstadoSocio = 'Activo' | 'Inactivo' | 'Suspendido'
export type EstadoMembresia = 'Activa' | 'Cancelada'
export type SituacionCuota = 'Futura' | 'Vigente' | 'PorVencer' | 'Vencida' | 'Cancelada'
export type MedioPago = 'Efectivo' | 'Transferencia' | 'Tarjeta' | 'MercadoPago'
export type EstadoPago = 'Pendiente' | 'Pagado' | 'Anulado'
export type FiltroCuotas = 'Vencidas' | 'PorVencer' | 'ConDeuda'

/** Fecha calendario "yyyy-MM-dd". */
export type FechaISO = string

export interface Usuario {
  id: string
  email: string
  nombre: string
  rol: Rol
  socioId: number | null
  emailConfirmado: boolean
}

export interface LoginResponse {
  token: string
  expiraUtc: string
  usuario: Usuario
}

export interface Pagina<T> {
  items: T[]
  total: number
  pagina: number
  tamanioPagina: number
}

export interface ContactoEmergencia {
  nombre: string | null
  telefono: string | null
  vinculo: string | null
}

export interface SocioListado {
  id: number
  nombre: string
  apellido: string
  dni: string
  email: string
  telefono: string | null
  estado: EstadoSocio
  emailConfirmado: boolean
  vencimientoCuota: FechaISO | null
  situacionCuota: SituacionCuota | null
  tieneDeuda: boolean
}

export interface SocioDetalle {
  id: number
  nombre: string
  apellido: string
  dni: string
  email: string
  emailConfirmado: boolean
  telefono: string | null
  fechaNacimiento: FechaISO | null
  estado: EstadoSocio
  fechaInscripcion: string
  contactoEmergencia: ContactoEmergencia
  aptoFisicoVencimiento: FechaISO | null
}

export interface GuardarSocio {
  nombre: string
  apellido: string
  dni: string
  email: string
  telefono: string | null
  fechaNacimiento: FechaISO | null
  contactoEmergencia: ContactoEmergencia
  password?: string
}

export interface Plan {
  id: number
  nombre: string
  precio: number
  duracionDias: number
  cantidadAccesos: number | null
  activo: boolean
}

export interface GuardarPlan {
  nombre: string
  precio: number
  duracionDias: number
  cantidadAccesos: number | null
}

export interface Membresia {
  id: number
  socioId: number
  socioNombre: string
  socioDni: string
  planId: number
  planNombre: string
  cantidadAccesos: number | null
  fechaInicio: FechaISO
  fechaVencimiento: FechaISO
  precio: number
  pagado: number
  pendienteDeConfirmar: number
  saldo: number
  estado: EstadoMembresia
  situacion: SituacionCuota
  diasRestantes: number
}

export interface CrearMembresia {
  planId: number
  fechaInicio: FechaISO | null
  precio: number | null
}

export interface Pago {
  id: number
  membresiaId: number
  socioId: number
  socioNombre: string
  planNombre: string
  importe: number
  fecha: string
  medioPago: MedioPago
  estado: EstadoPago
  observaciones: string | null
  motivoAnulacion: string | null
  registradoPor: string | null
}

export interface RegistrarPago {
  importe: number
  medioPago: MedioPago
  pendiente: boolean
  observaciones: string | null
}

export interface ListadoPagos {
  items: Pago[]
  totalCobrado: number
  totalPendiente: number
}

export interface ResumenAdmin {
  sociosActivos: number
  sociosSuspendidos: number
  cuotasVencidas: number
  cuotasPorVencer: number
  sociosConDeuda: number
  cobradoMes: number
  pagosPendientes: number
}

export interface EvolucionMes {
  /** "yyyy-MM" */
  mes: string
  cobrado: number
  sociosActivos: number
  sociosNuevos: number
}

// ---------- Fase 2: acceso ----------

export type MetodoAcceso = 'QR' | 'DNI' | 'Manual'
export type TipoResultadoAcceso = 'Entrada' | 'Salida' | 'Rechazado'

export interface EvaluacionAcceso {
  permitido: boolean
  motivos: string[]
  avisos: string[]
  planNombre: string | null
  vencimiento: FechaISO | null
  diasRestantes: number | null
  accesosUsados: number | null
  accesosTotales: number | null
}

export interface ResultadoAcceso {
  tipo: TipoResultadoAcceso
  permitido: boolean
  socioNombre: string | null
  motivos: string[]
  avisos: string[]
  evaluacion: EvaluacionAcceso | null
  adentro: number
}

export interface Ocupacion {
  adentro: number
  capacidad: number
}

export interface QrSocio {
  token: string
  expiraUtc: string
  validezSegundos: number
  estado: EvaluacionAcceso
}

export interface Asistencia {
  id: number
  socioId: number
  socioNombre: string
  socioDni: string
  fechaEntrada: string
  fechaSalida: string | null
  salidaAutomatica: boolean
  metodo: MetodoAcceso
  dispositivo: string | null
  minutosAdentro: number | null
}

export interface IntentoAcceso {
  id: number
  fecha: string
  metodo: MetodoAcceso
  socioId: number | null
  socioNombre: string | null
  dniIngresado: string | null
  dispositivo: string | null
  motivos: string
}

export interface MisAsistencias {
  visitasEsteMes: number
  accesosUsados: number | null
  accesosTotales: number | null
  items: Asistencia[]
}

export interface Concurrencia {
  semanas: number
  celdas: { diaSemana: number; hora: number; promedio: number }[]
}

export interface Dispositivo {
  id: number
  nombre: string
  activo: boolean
  fechaAlta: string
  ultimaConexion: string | null
}

export interface DispositivoCreado {
  dispositivo: Dispositivo
  token: string
}
