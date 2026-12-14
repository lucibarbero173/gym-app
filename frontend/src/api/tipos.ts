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
