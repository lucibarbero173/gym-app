// Fase 3: profesores, horarios, rutinas y sesiones.
import { CLAVE_ADMIN, CLAVE_DEV, dia, fin, hoy, iniciarSesion, msg, ok, req, sql, subir } from './comun.mjs'

const admin = (await iniciarSesion('admin@gym.local', CLAVE_ADMIN)).d.token
const lc = await iniciarSesion('profesor@gym.local', CLAVE_DEV); const carla = lc.d.token
ok('login profe trae su nombre', lc.d.usuario?.nombre === 'Carla Profe', lc.d.usuario?.nombre)
const juan = (await iniciarSesion('socio@gym.local', CLAVE_DEV)).d.token

let r = await req(carla, 'GET', '/profesor/resumen'); ok('resumen profe', r.s === 200 && r.d.alumnos === 1, `alumnos=${r.d.alumnos} horarios=${r.d.misHorarios?.length}`)
r = await req(carla, 'GET', '/ejercicios'); ok('biblioteca', r.s === 200 && r.d.length >= 30, r.d.length)
const ej = Object.fromEntries(r.d.map((e) => [e.nombre, e.id]))
r = await req(carla, 'POST', '/ejercicios', { nombre: 'press de banca plano', grupoMuscular: 'Pecho' }); ok('ejercicio duplicado (sin importar mayúsculas) → 400', r.s === 400, msg(r))
r = await req(carla, 'POST', '/ejercicios', { nombre: 'Remo invertido', grupoMuscular: 'Espalda', videoUrl: 'javascript:alert(1)' }); ok('video con link inválido → 400', r.s === 400, msg(r))
r = await req(juan, 'GET', '/ejercicios'); ok('socio no ve biblioteca (403)', r.s === 403)
r = await req(carla, 'GET', '/socios'); ok('profe no ve /socios de admin (403)', r.s === 403)

// Alta de profesor
const n = Math.floor(Math.random() * 90000) + 10000
const nuevo = { nombre: 'Pedro', apellido: 'Núñez', dni: '27' + n, email: `pedro${n}@gym.local`, telefono: '11 4444', especialidad: 'Fuerza', password: 'Pedro12345' }
r = await req(admin, 'POST', '/profesores', nuevo); ok('admin crea profesor', r.s === 201, msg(r)); const pedroId = r.d.id
r = await req(admin, 'POST', '/profesores', { ...nuevo, email: 'otro' + nuevo.email }); ok('DNI duplicado → 400', r.s === 400, msg(r))
r = await req(admin, 'PUT', `/profesores/${pedroId}/horarios`, { horarios: [{ dia: 'Martes', desde: '08:00', hasta: '12:00' }, { dia: 'Martes', desde: '11:00', hasta: '13:00' }] }); ok('horarios superpuestos → 400', r.s === 400, msg(r))
r = await req(admin, 'PUT', `/profesores/${pedroId}/horarios`, { horarios: [{ dia: 'Martes', desde: '08:00', hasta: '12:00', actividad: 'Sala' }] }); ok('horarios ok', r.s === 200 && r.d.horarios.length === 1)
r = await req(carla, 'GET', '/profesores/horarios'); ok('profe ve grilla de horarios', r.s === 200 && r.d.length >= 4, r.d.length)
r = await req(carla, 'GET', '/profesores'); ok('profe no gestiona profesores (403)', r.s === 403)
const pedro = (await iniciarSesion(nuevo.email, nuevo.password)).d.token

// Alumnos
r = await req(pedro, 'GET', '/alumnos'); ok('Pedro sin alumnos', r.s === 200 && r.d.length === 0)
r = await req(pedro, 'GET', '/alumnos?todos=true&busqueda=gomez'); ok('busca socios activos (sin acentos)', r.s === 200 && r.d.length === 1, r.d[0]?.nombre + ' ' + r.d[0]?.apellido); const anaId = r.d[0]?.id
r = await req(pedro, 'GET', `/alumnos/${anaId}`); ok('ficha de alumno sin datos sensibles', r.s === 200 && !('dni' in r.d), Object.keys(r.d).join(','))

// Rutina de Pedro para Ana
const rutinaBase = (dias) => ({ socioId: anaId, nombre: 'Fuerza inicial', objetivo: 'Fuerza', fechaInicio: hoy, dias })
r = await req(pedro, 'POST', '/rutinas', rutinaBase([{ nombre: 'Día único', diasSemana: ['Lunes'], ejercicios: [] }])); ok('crea borrador con día vacío', r.s === 201 && r.d.estado === 'Borrador'); const rp = r.d
r = await req(pedro, 'POST', `/rutinas/${rp.id}/activar`); ok('no activa con día vacío → 400', r.s === 400, msg(r))
r = await req(pedro, 'PUT', `/rutinas/${rp.id}`, rutinaBase([{ id: rp.dias[0].id, nombre: 'Día único', diasSemana: ['Lunes', 'Jueves'], ejercicios: [{ ejercicioId: ej['Sentadilla'], series: 3, repeticionesMin: 5, pesoSugerido: 60 }, { ejercicioId: ej['Plancha'], series: 3, repeticionesMin: 12, repeticionesMax: 8 }] }]))
ok('max < min → 400', r.s === 400, msg(r))
r = await req(pedro, 'PUT', `/rutinas/${rp.id}`, rutinaBase([{ id: rp.dias[0].id, nombre: 'Día único', diasSemana: ['Lunes', 'Jueves'], ejercicios: [{ ejercicioId: ej['Sentadilla'], series: 3, repeticionesMin: 5, pesoSugerido: 60 }, { ejercicioId: ej['Plancha'], series: 3, segundos: 30 }] }]))
ok('edita rutina', r.s === 200 && r.d.dias[0].ejercicios.length === 2 && r.d.dias[0].diasSemana.length === 2)
r = await req(pedro, 'POST', `/rutinas/${rp.id}/activar`); ok('activa', r.s === 200 && r.d.estado === 'Activa')
r = await req(carla, 'GET', `/rutinas/${rp.id}`); ok('Carla ve la rutina de Pedro sin poder editar', r.s === 200 && r.d.puedeEditar === false)
r = await req(carla, 'PUT', `/rutinas/${rp.id}`, rutinaBase([])); ok('Carla no edita la de Pedro (403)', r.s === 403, msg(r))
r = await req(carla, 'POST', `/rutinas/${rp.id}/duplicar`, { socioId: anaId }); ok('Carla la duplica como borrador suyo', r.s === 200 && r.d.estado === 'Borrador' && r.d.puedeEditar, r.d.profesor); const copia = r.d
r = await req(carla, 'POST', `/rutinas/${copia.id}/activar`); ok('activar copia finaliza la anterior', r.s === 200)
r = await req(pedro, 'GET', `/rutinas/${rp.id}`); ok('la de Pedro quedó Finalizada', r.d.estado === 'Finalizada')
r = await req(pedro, 'PUT', `/rutinas/${rp.id}`, rutinaBase([])); ok('finalizada no se edita → 400', r.s === 400, msg(r))
r = await req(pedro, 'POST', `/rutinas/${copia.id}/reasignar`, { profesorId: pedroId }); ok('profe no reasigna (403)', r.s === 403)
r = await req(admin, 'POST', `/rutinas/${copia.id}/reasignar`, { profesorId: pedroId }); ok('admin reasigna', r.s === 200 && r.d.profesorId === pedroId)
r = await req(admin, 'POST', `/rutinas/${copia.id}/reasignar`, { profesorId: lc.d.usuario.id }); // id inválido tipo Guid → 400
r = await req(pedro, 'GET', '/alumnos'); ok('Ana ahora es alumna de Pedro', r.d.some((a) => a.id === anaId && a.esMiAlumno))

// Socio: rutina y sesiones
r = await req(juan, 'GET', '/mi/rutina'); ok('socio ve su rutina activa', r.s === 200 && r.d.dias.length === 3, `sugerido=${r.d.diaSugeridoId}`)
const diaA = r.d.dias[0]; const press = diaA.ejercicios[0].prescripcion
ok('prescripción del press 4×8-10 40kg', press.series === 4 && press.repeticionesMax === 10, `${press.series}x${press.repeticionesMin}-${press.repeticionesMax} ${press.pesoSugerido}`)
const sesion = (reps) => ({ rutinaDiaId: diaA.id, ejercicios: [{ rutinaEjercicioId: press.id, series: Array.from({ length: 4 }, () => ({ repeticiones: reps, peso: 40 })) }], comentario: 'Bien' })
r = await req(juan, 'POST', '/mi/sesiones', sesion(10)); const sesion1 = r.d.sesion?.id; ok('registra sesión 1', r.s === 200 && r.d.sugerencias.length === 0, `series=${r.d.sesion?.ejercicios[0]?.series.length}`)
r = await req(juan, 'POST', '/mi/sesiones', { rutinaDiaId: diaA.id, ejercicios: [{ rutinaEjercicioId: 999999, series: [{ repeticiones: 1 }] }] }); ok('ejercicio ajeno → 400', r.s === 400, msg(r))
r = await req(juan, 'POST', '/mi/sesiones', { rutinaDiaId: diaA.id, ejercicios: [] }); ok('sesión vacía → 400', r.s === 400, msg(r))
r = await req(juan, 'GET', '/rutinas'); ok('socio no usa /rutinas (403)', r.s === 403)
r = await req(carla, 'GET', '/mi/rutina'); ok('profe no usa /mi/rutina (403)', r.s === 403)

// Baja de profesor
r = await req(admin, 'PATCH', `/profesores/${pedroId}/activo`, { activo: false }); ok('baja de Pedro', r.s === 200 && !r.d.activo)
r = await iniciarSesion(nuevo.email, nuevo.password); ok('Pedro dado de baja no entra', r.s === 400, msg(r))
r = await req(pedro, 'GET', '/alumnos'); ok('token viejo de Pedro inactivo → 403', r.s === 403, msg(r))
await req(admin, 'PATCH', `/profesores/${pedroId}/activo`, { activo: true })

// ---------- Aviso para subir la carga (hacen falta dos sesiones en días distintos) ----------
if (sql) {
  sql(`UPDATE "SesionesEntrenamiento" SET "Fecha" = "Fecha" - 2, "FechaRegistro" = "FechaRegistro" - interval '2 days' WHERE "Id" = ${sesion1}`)
  r = await req(juan, 'GET', '/mi/rutina'); ok('muestra lo que hizo la última vez', r.d.dias[0].ejercicios[0].fechaUltimaVez === dia(-2) && r.d.dias[0].ejercicios[0].ultimaVez[0].peso === 40, msg(r))
  const incompleta = sesion(10); incompleta.ejercicios[0].series[0].repeticiones = 9
  r = await req(juan, 'POST', '/mi/sesiones', incompleta); ok('si le faltó una repetición, no sugiere subir', r.s === 200 && r.d.sugerencias.length === 0, msg(r))
  r = await req(juan, 'POST', '/mi/sesiones', sesion(10)); ok('dos sesiones completas con el mismo peso: sugiere subir', r.s === 200 && r.d.sugerencias.length === 1, msg(r))
  r = await req(juan, 'GET', '/mi/sesiones'); ok('repetir la sesión del día la reemplaza', r.d.length === 2, msg(r))
  r = await req(juan, 'GET', '/mi/rutina'); ok('el día queda hecho y con la sugerencia', r.d.dias[0].hechoHoy === true && !!r.d.dias[0].ejercicios[0].sugerencia, msg(r))
  r = await req(juan, 'GET', `/mi/ejercicios/${press.ejercicioId}/progreso`); ok('progreso del ejercicio', r.d.puntos.length === 2, msg(r))
  r = await req(carla, 'GET', '/profesor/resumen'); ok('el profe ve a Juan para subir la carga', r.d.paraSubirCarga.length === 1 && r.d.sesionesHoy.length === 1, msg(r))

  // ---------- El profe actualiza el peso indicado ----------
  const s0 = r.d.paraSubirCarga[0].sugerencia
  ok('el aviso trae el peso actual, el indicado y el propuesto', s0.rutinaEjercicioId === press.id && s0.pesoActual === 40 && s0.pesoIndicado === 40 && s0.pesoPropuesto === 42.5, JSON.stringify(s0))
  const rutaPeso = `/rutinas/ejercicios/${press.id}/peso`
  const ejercicioDeJuan = async () => (await req(juan, 'GET', '/mi/rutina')).d.dias[0].ejercicios[0]
  const paraSubir = async () => (await req(carla, 'GET', '/profesor/resumen')).d.paraSubirCarga.length
  r = await req(juan, 'PATCH', rutaPeso, { peso: 45 }); ok('el socio no cambia el peso indicado (403)', r.s === 403)
  r = await req(pedro, 'PATCH', rutaPeso, { peso: 45 }); ok('otro profe tampoco (403)', r.s === 403, msg(r))
  r = await req(carla, 'PATCH', rutaPeso, { peso: 0 }); ok('peso 0 → 400', r.s === 400, msg(r))
  r = await req(carla, 'PATCH', rutaPeso, {}); ok('sin peso → 400', r.s === 400, msg(r))
  r = await req(carla, 'PATCH', '/rutinas/ejercicios/999999/peso', { peso: 45 }); ok('ejercicio inexistente → 404', r.s === 404, msg(r))
  r = await req(admin, 'GET', `/rutinas/${rp.id}`); r = await req(admin, 'PATCH', `/rutinas/ejercicios/${r.d.dias[0].ejercicios[0].id}/peso`, { peso: 70 }); ok('rutina finalizada → 400', r.s === 400, msg(r))
  let e = await ejercicioDeJuan(); ok('completar todo no cambia solo el peso indicado', e.prescripcion.pesoSugerido === 40 && e.pesoNuevo === false)

  const socioId = (await req(carla, 'GET', '/profesor/resumen')).d.paraSubirCarga[0].socioId
  r = await req(carla, 'GET', `/alumnos/${socioId}`); ok('quien armó la rutina puede actualizar pesos', r.d.puedeActualizarPesos === true && r.d.sugerencias.length === 1)
  r = await req(pedro, 'GET', `/alumnos/${socioId}`); ok('otro profe ve el aviso pero no puede actualizar', r.d.puedeActualizarPesos === false && r.d.sugerencias.length === 1)

  r = await req(carla, 'PATCH', rutaPeso, { peso: 42.5 }); ok('el profe actualiza el peso', r.s === 200 && r.d.pesoSugerido === 42.5 && r.d.series === 4, msg(r))
  ok('el aviso del profe desaparece', (await paraSubir()) === 0)
  r = await req(admin, 'GET', `/historial?socioId=${socioId}`); ok('el cambio de peso queda en el historial', JSON.stringify(r.d).includes('40 kg → 42,5 kg') || JSON.stringify(r.d).includes('40 kg → 42.5 kg'), msg(r))
  e = await ejercicioDeJuan(); ok('si ya entrenó hoy, al corregir ve lo que hizo', e.prescripcion.pesoSugerido === 42.5 && e.pesoNuevo === false && e.ultimaVez[0].peso === 40)

  // Al día siguiente (se corren las sesiones un día para atrás).
  const correr = (d) => sql(`UPDATE "SesionesEntrenamiento" SET "Fecha" = "Fecha" + ${d}, "FechaRegistro" = "FechaRegistro" + interval '${d} days' WHERE "SocioId" = ${socioId}`)
  correr(-1)
  e = await ejercicioDeJuan(); ok('la próxima vez arranca con el peso nuevo, sin aviso de subir', e.pesoNuevo === true && e.sugerencia === null && e.ultimaVez[0].peso === 40)

  // Con el cambio anterior a las sesiones: el socio sigue con 40 aunque le indicaron 42,5.
  sql(`UPDATE "RutinaEjercicios" SET "FechaPesoSugerido" = now() - interval '20 days' WHERE "Id" = ${press.id}`)
  e = await ejercicioDeJuan(); ok('ya entrenó después del cambio: se precarga lo último y se lo anima a subir', e.pesoNuevo === false && e.sugerencia?.pesoIndicado === 42.5)
  ok('al profe no se le avisa si ya indicó más', (await paraSubir()) === 0)

  // El mismo efecto al cambiar el peso desde el editor de la rutina.
  const rutinaJuan = (await req(carla, 'GET', '/alumnos/' + socioId)).d.rutinas.find((x) => x.estado === 'Activa').id
  const guardarRutina = async (peso) => {
    const x = (await req(carla, 'GET', `/rutinas/${rutinaJuan}`)).d
    if (peso) x.dias[0].ejercicios[0].pesoSugerido = peso
    return req(carla, 'PUT', `/rutinas/${rutinaJuan}`, x)
  }
  r = await guardarRutina(); e = await ejercicioDeJuan(); ok('guardar la rutina sin tocar el peso no lo marca como nuevo', r.s === 200 && e.pesoNuevo === false, msg(r))
  r = await guardarRutina(45); e = await ejercicioDeJuan(); ok('cambiarlo desde el editor también se nota', r.s === 200 && e.pesoNuevo === true && e.prescripcion.pesoSugerido === 45, msg(r))
  correr(1)
} else console.log('OMITIDA aviso para subir la carga: no se encontró psql')

fin()
