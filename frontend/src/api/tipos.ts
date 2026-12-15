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
  /** El gimnasio usa la versión con actividades. */
  conActividades: boolean
  /** Si corresponde mostrarle las rutinas (al socio, según su plan). */
  usaRutinas: boolean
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
  inicioCuota: FechaISO | null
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

export interface Actividad {
  id: number
  nombre: string
  usaRutinas: boolean
  activa: boolean
}

/** Una actividad de un plan o de una cuota, con la parte del precio que le toca. */
export interface ParteActividad {
  actividadId: number
  nombre: string
  importe: number
}

export interface Plan {
  id: number
  nombre: string
  precio: number
  duracionDias: number
  cantidadAccesos: number | null
  activo: boolean
  actividades: ParteActividad[]
}

export interface GuardarPlan {
  nombre: string
  precio: number
  duracionDias: number
  cantidadAccesos: number | null
  actividades: { actividadId: number; importe: number }[]
}

export interface Membresia {
  actividades: ParteActividad[]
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

// ---------- Fase 3: entrenamiento ----------

export type DiaSemana = 'Lunes' | 'Martes' | 'Miercoles' | 'Jueves' | 'Viernes' | 'Sabado' | 'Domingo'
export type GrupoMuscular = 'Pecho' | 'Espalda' | 'Hombros' | 'Biceps' | 'Triceps' | 'Piernas' | 'Gluteos' | 'Abdomen' | 'Cardio' | 'CuerpoCompleto'
export type EstadoRutina = 'Borrador' | 'Activa' | 'Finalizada'
export type ObjetivoRutina = 'Hipertrofia' | 'Fuerza' | 'BajarDePeso' | 'Resistencia' | 'General'

/** Hora "HH:mm:ss" (TimeOnly). */
export type HoraISO = string

export interface Horario {
  dia: DiaSemana
  desde: HoraISO
  hasta: HoraISO
  actividad: string | null
}

export interface Profesor {
  id: number
  nombre: string
  apellido: string
  dni: string
  email: string
  emailConfirmado: boolean
  telefono: string | null
  especialidad: string | null
  activo: boolean
  fechaAlta: string
  alumnosActivos: number
  horarios: Horario[]
}

export interface GuardarProfesor {
  nombre: string
  apellido: string
  dni: string
  email: string
  telefono: string | null
  especialidad: string | null
  password?: string
}

export interface FranjaHorario extends Horario {
  profesorId: number
  profesor: string
}

export interface Ejercicio {
  id: number
  nombre: string
  grupoMuscular: GrupoMuscular
  descripcion: string | null
  videoUrl: string | null
  activo: boolean
}

export interface GuardarEjercicio {
  nombre: string
  grupoMuscular: GrupoMuscular | ''
  descripcion: string | null
  videoUrl: string | null
}

export interface RutinaEjercicio {
  id: number
  ejercicioId: number
  ejercicio: string
  grupoMuscular: GrupoMuscular
  videoUrl: string | null
  orden: number
  series: number
  repeticionesMin: number | null
  repeticionesMax: number | null
  segundos: number | null
  pesoSugerido: number | null
  descansoSegundos: number | null
  nota: string | null
}

export interface RutinaDia {
  id: number
  orden: number
  nombre: string
  diasSemana: DiaSemana[]
  ejercicios: RutinaEjercicio[]
}

export interface RutinaListado {
  id: number
  nombre: string
  socioId: number
  socio: string
  profesorId: number
  profesor: string
  objetivo: ObjetivoRutina
  estado: EstadoRutina
  fechaInicio: FechaISO
  fechaFin: FechaISO | null
  cantidadDias: number
  fechaModificacion: string
}

export interface Rutina extends Omit<RutinaListado, 'cantidadDias'> {
  observaciones: string | null
  puedeEditar: boolean
  dias: RutinaDia[]
}

export interface GuardarRutinaEjercicio {
  id: number | null
  ejercicioId: number
  series: number
  repeticionesMin: number | null
  repeticionesMax: number | null
  segundos: number | null
  pesoSugerido: number | null
  descansoSegundos: number | null
  nota: string | null
}

export interface GuardarRutina {
  socioId: number
  nombre: string
  objetivo: ObjetivoRutina
  fechaInicio: FechaISO
  fechaFin: FechaISO | null
  observaciones: string | null
  profesorId?: number | null
  dias: { id: number | null; nombre: string; diasSemana: DiaSemana[]; ejercicios: GuardarRutinaEjercicio[] }[]
}

export interface SerieRealizada {
  numeroSerie: number
  repeticiones: number | null
  segundos: number | null
  peso: number | null
}

export interface Sesion {
  id: number
  fecha: FechaISO
  fechaRegistro: string
  dia: string
  comentario: string | null
  ejercicios: { ejercicioId: number; ejercicio: string; series: SerieRealizada[] }[]
}

export interface SugerenciaCarga {
  rutinaEjercicioId: number
  ejercicioId: number
  ejercicio: string
  mensaje: string
  /** Con el que viene completando todo. */
  pesoActual: number
  /** El que figura en la rutina. */
  pesoIndicado: number | null
  pesoPropuesto: number
}

export interface AlumnoListado {
  id: number
  nombre: string
  apellido: string
  estado: EstadoSocio
  esMiAlumno: boolean
  rutinaActiva: string | null
  profesorRutina: string | null
  ultimaVisita: string | null
  ultimaSesion: FechaISO | null
}

export interface Alumno {
  id: number
  nombre: string
  apellido: string
  edad: number | null
  email: string
  telefono: string | null
  contactoEmergencia: ContactoEmergencia
  estado: EstadoSocio
  esMiAlumno: boolean
  adentroAhora: boolean
  visitasEsteMes: number
  ultimaVisita: string | null
  rutinas: RutinaListado[]
  ultimasSesiones: Sesion[]
  sugerencias: SugerenciaCarga[]
  /** Es mi alumno y compartió sus fotos de progreso conmigo. */
  fotosCompartidas: boolean
  /** Puedo cambiar los pesos de su rutina activa (la armé yo). */
  puedeActualizarPesos: boolean
}

export interface ResumenProfesor {
  nombre: string
  alumnos: number
  adentroAhora: { socioId: number; nombre: string; detalle: string | null }[]
  sesionesHoy: { sesionId: number; socioId: number; socio: string; dia: string; fechaRegistro: string }[]
  paraSubirCarga: { socioId: number; socio: string; sugerencia: SugerenciaCarga }[]
  sinVenir: { socioId: number; nombre: string; detalle: string | null }[]
  borradores: RutinaListado[]
  misHorarios: FranjaHorario[]
  /** Desde cuántos días sin venir aparece en la lista (el mismo umbral que la alerta). */
  diasSinVenir: number
}

export interface MiEjercicio {
  prescripcion: RutinaEjercicio
  ultimaVez: SerieRealizada[]
  fechaUltimaVez: FechaISO | null
  sugerencia: SugerenciaCarga | null
  /** El profe cambió el peso después de la última vez que lo hizo. */
  pesoNuevo: boolean
}

export interface MiDia {
  id: number
  orden: number
  nombre: string
  diasSemana: DiaSemana[]
  hechoHoy: boolean
  ejercicios: MiEjercicio[]
}

export interface MiRutina {
  id: number
  nombre: string
  objetivo: ObjetivoRutina
  profesor: string
  fechaInicio: FechaISO
  fechaFin: FechaISO | null
  observaciones: string | null
  diaSugeridoId: number | null
  sesionesEsteMes: number
  dias: MiDia[]
}

export interface RegistrarSesion {
  rutinaDiaId: number
  comentario: string | null
  ejercicios: { rutinaEjercicioId: number; series: { repeticiones: number | null; segundos: number | null; peso: number | null }[] }[]
}

export interface ResultadoSesion {
  sesion: Sesion
  sugerencias: SugerenciaCarga[]
}

export interface ProgresoEjercicio {
  ejercicioId: number
  ejercicio: string
  puntos: { fecha: FechaISO; pesoMaximo: number | null; repeticionesTotales: number; volumen: number; series: number }[]
}

// ---------- Fase 4: evolución, fotos y dashboard ----------

export type CampoMedida = 'peso' | 'cintura' | 'cadera' | 'pecho' | 'brazo' | 'pierna'

export interface Medicion {
  id: number
  fecha: FechaISO
  peso: number | null
  cintura: number | null
  cadera: number | null
  pecho: number | null
  brazo: number | null
  pierna: number | null
  nota: string | null
}

export type GuardarMedicion = Omit<Medicion, 'id'>

export interface MesEvolucion extends Record<CampoMedida, number | null> {
  anio: number
  mes: number
  mediciones: number
}

export interface Evolucion {
  mediciones: Medicion[]
  meses: MesEvolucion[]
}

export type PoseFoto = 'Frente' | 'Perfil' | 'Espalda'

export interface Foto {
  id: number
  fecha: FechaISO
  pose: PoseFoto
  ancho: number
  alto: number
}

export interface Objetivos {
  peso: { meta: number; inicial: number; actual: number | null; porcentaje: number; desde: FechaISO; alcanzado: FechaISO | null } | null
  dias: { meta: number; estaSemana: number; semanasCumplidasMes: number; semanasMes: number } | null
  logros: { descripcion: string; fecha: FechaISO }[]
}

export interface DashboardSocio {
  diasEntrenadosMes: number
  diasEntrenadosMesAnterior: number
  diasDelMes: FechaISO[]
  minutosMes: number
  caloriasEstimadas: number
  caloriasConPesoReferencia: boolean
  peso: { actual: number; fecha: FechaISO; diferencia: number | null; comparadoCon: FechaISO | null } | null
  objetivos: Objetivos
}

// ---------- Fase 5: notificaciones e historial ----------

export type TipoNotificacion =
  | 'CuotaPorVencer'
  | 'RecordatorioPago'
  | 'SinVenir'
  | 'Cumpleanios'
  | 'SubirCarga'
  | 'Resumen'
  | 'MedallaGanada'
  | 'DesafioCumplido'
  | 'CanjePedido'
  | 'CanjeEntregado'
  | 'CanjeCancelado'
  | 'FallaReportada'

export interface Notificacion {
  id: number
  tipo: TipoNotificacion
  titulo: string
  mensaje: string
  link: string | null
  fecha: string
  leida: boolean
}

export interface ItemHistorial {
  id: number
  fecha: string
  usuarioId: string | null
  /** Quién lo hizo. Null = el sistema. */
  usuario: string | null
  socioId: number | null
  socio: string | null
  entidad: string
  entidadId: string
  accion: string
  detalle: string
}

export interface FiltrosHistorial {
  usuarios: { id: string; nombre: string; rol: string }[]
  entidades: string[]
}

export interface EjecucionAlertas {
  id: number
  dia: string
  inicio: string
  fin: string | null
  manual: boolean
  generadas: number
  error: string | null
}

// ---------- Fase 6: negocio ----------

export interface CategoriaGasto {
  id: number
  nombre: string
  activa: boolean
  cantidadGastos: number
}

export type EstadoGasto = 'Registrado' | 'Anulado'

export interface Gasto {
  id: number
  fecha: string
  categoriaId: number
  categoria: string
  descripcion: string
  importe: number
  medioPago: MedioPago
  proveedor: string | null
  esFijo: boolean
  tieneComprobante: boolean
  comprobanteEsPdf: boolean
  estado: EstadoGasto
  motivoAnulacion: string | null
  registradoPor: string | null
  fechaRegistro: string
}

export interface GuardarGasto {
  fecha: string
  categoriaId: number | null
  descripcion: string
  importe: number
  medioPago: MedioPago
  proveedor: string | null
  esFijo: boolean
}

export interface TotalCategoria {
  categoriaId: number
  categoria: string
  total: number
}

export interface ListadoGastos {
  items: Gasto[]
  total: number
  porCategoria: TotalCategoria[]
}

export interface GastoFijoPropuesto {
  origenId: number
  categoriaId: number
  categoria: string
  descripcion: string
  importeAnterior: number
  fechaAnterior: string
  fechaPropuesta: string
  medioPago: MedioPago
  proveedor: string | null
}

export type NivelRiesgo = 'Bajo' | 'Medio' | 'Alto'

export interface RiesgoSocio {
  socioId: number
  nombre: string
  puntaje: number
  nivel: NivelRiesgo
  motivos: string[]
  ultimaVisita: string | null
  visitasSemanaActual: number
  visitasSemanaAnterior: number
  riesgoAltoDesde: string | null
}

export interface Intelligence {
  mes: string
  esMesActual: boolean
  socios: {
    activos: number
    inactivos: number
    nuevos: number
    bajas: number
    detalleBajas: { id: number; nombre: string; detalle: string }[]
    renovadas: number
    noRenovadas: number
    renovacionEnPlazo: number
    porcentajeRenovacion: number | null
  }
  finanzas: {
    ingresos: number
    gastos: number
    resultado: number
    margen: number | null
    gastosPorCategoria: TotalCategoria[]
    proyeccion: {
      total: number
      cobrado: number
      saldoCuotasDelMes: number
      renovacionesEsperadas: number
      cuotasPorRenovar: number
      tasaRenovacionUsada: number
    } | null
  }
  uso: {
    sociosConCuota: number
    regulares: number
    porcentajeRegulares: number | null
    visitas: number
    horariosPico: { dia: DiaSemana; hora: number; visitas: number }[]
  }
  profesores: { profesorId: number; nombre: string; alumnos: number }[]
  /** Null en la versión sin actividades. */
  actividades: { actividadId: number | null; actividad: string; socios: number; ingresos: number }[] | null
  riesgo: { alto: number; medio: number; principales: RiesgoSocio[] }
}

export interface IntelligenceMes {
  mes: string
  ingresos: number
  gastos: number
  resultado: number
  nuevos: number
  bajas: number
  activos: number
}

// ---------- Fase 7: gamificación ----------

export type TipoMedalla = 'AsistenciasMes' | 'RachaSemanas' | 'VisitasTotales' | 'MetasPeso' | 'Antiguedad'
export type TipoDesafio = 'Visitas' | 'Entrenamientos'
export type EstadoDesafio = 'Proximo' | 'EnCurso' | 'Terminado'
export type EstadoCanje = 'Pendiente' | 'Entregado' | 'Cancelado'
export type TipoMovimientoPuntos = 'Asistencia' | 'Entrenamiento' | 'Medalla' | 'Desafio' | 'Canje' | 'CanjeDevuelto'

export interface Racha {
  actual: number
  mejor: number
  metaDias: number
  diasEstaSemana: number
  metaPropia: boolean
}

export interface ResumenGamificacion {
  saldo: number
  puntosMes: number
  racha: Racha
  puestoRanking: number | null
  ocultoEnRanking: boolean
  medallasGanadas: number
  proximaMedalla: { id: number; nombre: string; descripcion: string; progreso: number; umbral: number } | null
  canjesPendientes: number
}

export interface MedallaProgreso {
  id: number
  tipo: TipoMedalla
  nombre: string
  descripcion: string
  umbral: number
  puntos: number
  progreso: number
  ganada: FechaISO | null
  veces: number
}

export interface FilaRanking {
  puesto: number
  socioId: number
  nombre: string
  puntos: number
  esVos: boolean
}

export interface Ranking {
  mes: string
  filas: FilaRanking[]
  yo: FilaRanking | null
  oculto: boolean
}

export interface DesafioSocio {
  id: number
  nombre: string
  descripcion: string | null
  tipo: TipoDesafio
  meta: number
  progreso: number
  fechaInicio: FechaISO
  fechaFin: FechaISO
  puntosPremio: number
  estado: EstadoDesafio
  cumplido: FechaISO | null
}

export interface Premio {
  id: number
  nombre: string
  descripcion: string | null
  costoPuntos: number
  stock: number | null
  activo: boolean
}

export interface Canje {
  id: number
  socioId: number
  socio: string
  premioId: number
  premio: string
  puntos: number
  estado: EstadoCanje
  fechaSolicitud: string
  fechaResolucion: string | null
  motivoCancelacion: string | null
}

export interface MovimientoPuntos {
  id: number
  fecha: FechaISO
  puntos: number
  tipo: TipoMovimientoPuntos
  descripcion: string
}

export interface Medalla {
  id: number
  tipo: TipoMedalla
  nombre: string
  descripcion: string
  umbral: number
  puntos: number
  activa: boolean
  ganadas: number
}

export interface GuardarMedalla {
  tipo: TipoMedalla
  nombre: string
  descripcion: string
  umbral: number
  puntos: number
  activa: boolean
}

export interface Desafio {
  id: number
  nombre: string
  descripcion: string | null
  tipo: TipoDesafio
  meta: number
  fechaInicio: FechaISO
  fechaFin: FechaISO
  puntosPremio: number
  activo: boolean
  estado: EstadoDesafio
  cumplidos: number
}

export interface GuardarDesafio {
  nombre: string
  descripcion: string | null
  tipo: TipoDesafio
  meta: number
  fechaInicio: FechaISO
  fechaFin: FechaISO
  puntosPremio: number
  activo: boolean
}

export interface GuardarPremio {
  nombre: string
  descripcion: string | null
  costoPuntos: number
  stock: number | null
  activo: boolean
}

export interface MedallaGanada {
  medallaId: number
  nombre: string
  descripcion: string
  fecha: FechaISO
  veces: number
}

export interface GamificacionSocio {
  saldo: number | null
  puntosMes: number | null
  racha: Racha
  medallas: MedallaGanada[]
}

export interface CumplidoDesafio {
  socioId: number
  socio: string
  fecha: FechaISO
}

// ---------- Fase 8: equipamiento ----------

export type CategoriaEquipo = 'Cardio' | 'Fuerza' | 'PesoLibre' | 'Accesorios' | 'Otros'
export type EstadoEquipo = 'Operativa' | 'ConFalla' | 'FueraDeServicio' | 'DadaDeBaja'
export type GravedadFalla = 'Leve' | 'Grave'
export type EstadoFalla = 'Reportada' | 'EnReparacion' | 'Resuelta'

export interface GuardarEquipo {
  nombre: string
  categoria: CategoriaEquipo
  marca: string | null
  modelo: string | null
  numeroSerie: string | null
  cantidad: number
  fechaCompra: FechaISO | null
  precioCompra: number | null
  garantiaHasta: FechaISO | null
  notas: string | null
}

export interface Equipo extends GuardarEquipo {
  id: number
  tieneFoto: boolean
  compraEnGastos: boolean
  estado: EstadoEquipo
  fallasAbiertas: number
  fechaBaja: FechaISO | null
  motivoBaja: string | null
  ultimoMantenimiento: FechaISO | null
  proximoMantenimiento: FechaISO | null
}

export interface Falla {
  id: number
  equipoId: number
  equipo: string
  descripcion: string
  gravedad: GravedadFalla
  estado: EstadoFalla
  tieneFoto: boolean
  fechaReporte: string
  reportadoPor: string | null
  fechaReparacion: FechaISO | null
  tecnico: string | null
  fechaResolucion: FechaISO | null
  trabajo: string | null
  costo: number | null
  enGastos: boolean
}

export interface GuardarTarea {
  nombre: string
  cadaDias: number
  proxima: FechaISO
  activa: boolean
}

export interface TareaMantenimiento extends GuardarTarea {
  id: number
  equipoId: number
  equipo: string
  ultima: FechaISO | null
  /** Negativo si está vencida. */
  diasRestantes: number
}

export interface MantenimientoHecho {
  id: number
  tareaId: number
  tarea: string
  fecha: FechaISO
  tecnico: string | null
  notas: string | null
  costo: number | null
  enGastos: boolean
  registradoPor: string | null
}

export interface EquipoDetalle {
  equipo: Equipo
  gastoTotal: number
  diasParado: number
  fallas: Falla[]
  tareas: TareaMantenimiento[]
  mantenimientos: MantenimientoHecho[]
}

interface CostoConGasto {
  costo: number | null
  cargarEnGastos: boolean
  medioPago: MedioPago | null
}

export interface ResolverFalla extends CostoConGasto {
  fecha: FechaISO
  trabajo: string
  tecnico: string | null
}

export interface RegistrarMantenimiento extends CostoConGasto {
  fecha: FechaISO
  tecnico: string | null
  notas: string | null
}

export interface ResumenEquipamiento {
  fueraDeServicio: number
  conFalla: number
  mantenimientosVencidos: number
  mantenimientosProximos: number
}

/** Lo que ve un profesor: sin precios ni costos. */
export interface EquipoSala {
  id: number
  nombre: string
  categoria: CategoriaEquipo
  marca: string | null
  modelo: string | null
  cantidad: number
  estado: EstadoEquipo
  tieneFoto: boolean
  fallas: { id: number; descripcion: string; gravedad: GravedadFalla; estado: EstadoFalla; fechaReporte: string }[]
}
