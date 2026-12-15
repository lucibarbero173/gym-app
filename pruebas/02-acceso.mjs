// Fase 2: ingreso por QR y DNI, reglas que bloquean, salida e ingreso manual.
import { CLAVE_ADMIN, CLAVE_DEV, dia, fechaAr, fin, hoy, login, msg, ok, req, reqLector, sql } from './comun.mjs'

const admin = await login('admin@gym.local', CLAVE_ADMIN)
const juan = await login('socio@gym.local', CLAVE_DEV)
const carla = await login('profesor@gym.local', CLAVE_DEV)
const buscar = async (texto) => { const d = (await req(admin, 'GET', `/socios?busqueda=${texto}`)).d; return (d.items ?? d)[0] }
let r

// ---------- Lector ----------
r = await req(admin, 'POST', '/dispositivos', { nombre: 'Molinete prueba' }); const lector = r.d.token; const lectorId = r.d.dispositivo.id
ok('alta de lector', !!lector, String(r.s))
r = await req(admin, 'GET', '/dispositivos'); ok('el token del lector no se vuelve a mostrar', !JSON.stringify(r.d).includes(lector))
r = await reqLector(lector, 'GET', '/kiosco/yo'); ok('el lector se identifica', r.d.nombre === 'Molinete prueba', msg(r))
r = await reqLector('dev_falso', 'GET', '/acceso/ocupacion'); ok('lector falso → 401', r.s === 401, msg(r))
r = await reqLector(lector, 'GET', '/socios'); ok('el lector no ve socios', r.s === 401 || r.s === 403, msg(r))
r = await reqLector(lector, 'POST', '/acceso/manual/1', { motivo: 'x' }); ok('el lector no autoriza ingresos manuales', r.s === 401 || r.s === 403, msg(r))
for (const [quien, tok] of [['socio', juan], ['profe', carla]]) {
  r = await req(tok, 'POST', '/acceso/dni', { dni: '30111222' }); ok(`un ${quien} no puede registrar ingresos → 403`, r.s === 403, msg(r))
}

const porDni = async (dni) => (await reqLector(lector, 'POST', '/acceso/dni', { dni })).d
const porQr = async (token) => (await reqLector(lector, 'POST', '/acceso/qr', { token })).d
const j = (x) => JSON.stringify(x)
let e

// ---------- Alta de socios para cada caso ----------
let n = 40000000
const plan = async (nombre, duracionDias, cantidadAccesos = null) => (await req(admin, 'POST', '/planes', { nombre, precio: 1000, duracionDias, cantidadAccesos })).d.id
const largo = await plan('Largo de prueba', 120)
const unAcceso = await plan('Un acceso de prueba', 120, 1)
async function socio({ planId = largo, inicio, paga }) {
  const dni = String(++n)
  const alta = await req(admin, 'POST', '/socios', { nombre: 'Caso', apellido: `Acceso${n}`, dni, email: `caso${n}@gym.local`, password: 'casoacceso1' })
  const s = { id: alta.d.id, dni }
  if (inicio) {
    s.cuota = (await req(admin, 'POST', `/socios/${s.id}/membresias`, { planId, fechaInicio: inicio })).d
    if (paga) await req(admin, 'POST', `/membresias/${s.cuota.id}/pagos`, { importe: paga, medioPago: 'Efectivo', pendiente: false })
  }
  return s
}

// ---------- Entra y sale ----------
const alDia = await socio({ inicio: dia(-45), paga: 1000 })
e = await porDni(alDia.dni)
ok('al día: entra', e.tipo === 'Entrada' && e.permitido && e.motivos.length === 0 && e.adentro === 1, j(e))
ok('sin apto cargado entra con aviso', e.avisos.some((a) => a.includes('apto físico')), j(e))
r = await reqLector(lector, 'GET', '/acceso/ocupacion'); ok('ocupación: 1', r.d.adentro === 1, msg(r))
r = await req(admin, 'GET', '/asistencias/adentro'); ok('figura adentro', r.d.length === 1 && r.d[0].socioId === alDia.id, msg(r))
e = await porDni(alDia.dni); ok('volver a escanear registra la salida', e.tipo === 'Salida' && e.adentro === 0, j(e))

// ---------- Reglas de la cuota ----------
const sinPlan = await socio({})
e = await porDni(sinPlan.dni); ok('sin plan: no entra', e.tipo === 'Rechazado' && !e.permitido && e.motivos.some((m) => m.includes('No hay un plan activo')), j(e))

const deudor = await socio({ inicio: dia(-45) })
e = await porDni(deudor.dni); ok('deuda pasada del plazo: no entra', !e.permitido && e.motivos.some((m) => m.includes('Cuota impaga')), j(e))
await req(admin, 'POST', `/membresias/${deudor.cuota.id}/pagos`, { importe: 999, medioPago: 'Efectivo', pendiente: false })
e = await porDni(deudor.dni); ok('si le falta una parte, tampoco', !e.permitido, j(e))
r = await req(admin, 'POST', `/membresias/${deudor.cuota.id}/pagos`, { importe: 1, medioPago: 'Transferencia', pendiente: true })
e = await porDni(deudor.dni); ok('con el pago sin confirmar, tampoco', !e.permitido, j(e))
await req(admin, 'PATCH', `/pagos/${r.d.id}/confirmar`)
e = await porDni(deudor.dni); ok('cuando termina de pagar, entra', e.tipo === 'Entrada', j(e))

const enPlazo = await socio({ inicio: hoy })
e = await porDni(enPlazo.dni); ok('cuota impaga dentro del plazo: entra con aviso', e.permitido && e.avisos.some((a) => a.includes('para pagar')), j(e))

const vencido = await socio({ inicio: dia(-120), paga: 1000 })
e = await porDni(vencido.dni); ok('venció ayer: no entra', !e.permitido && e.motivos.some((m) => m.includes(`La cuota venció el ${fechaAr(dia(-1))}`)), j(e))
const ultimoDia = await socio({ inicio: dia(-119), paga: 1000 })
e = await porDni(ultimoDia.dni); ok('vence hoy: todavía entra', e.permitido && e.avisos.includes('La cuota vence hoy.'), j(e))

const contado = await socio({ planId: unAcceso, inicio: dia(-45), paga: 1000 })
e = await porDni(contado.dni); ok('plan de 1 acceso: entra', e.tipo === 'Entrada', j(e))
await porDni(contado.dni)
e = await porDni(contado.dni); ok('volver el mismo día no gasta otro acceso', e.tipo === 'Entrada', j(e))
await porDni(contado.dni)

// ---------- Estado del socio ----------
const ana = await buscar('gomez')
e = await porDni(ana.dni); ok('suspendida: no entra', !e.permitido && e.motivos.some((m) => m.includes('suspendida')), j(e))
r = await req(admin, 'PATCH', `/socios/${alDia.id}/estado`, { estado: 'Inactivo' })
e = await porDni(alDia.dni); ok('inactivo: no entra', !e.permitido && e.motivos.some((m) => m.includes('dada de baja')), j(e))
await req(admin, 'PATCH', `/socios/${alDia.id}/estado`, { estado: 'Activo' })
await req(admin, 'PATCH', `/socios/${ana.id}/estado`, { estado: 'Activo' })
e = await porDni('99999999'); ok('DNI inexistente: no entra', !e.permitido && e.socioNombre === null, j(e))

// ---------- Lo que depende del paso del tiempo ----------
if (sql) {
  const conApto = await socio({ inicio: dia(-45), paga: 1000 })
  sql(`UPDATE "Socios" SET "AptoFisicoVencimiento" = '${dia(-1)}' WHERE "Id" = ${conApto.id}`)
  e = await porDni(conApto.dni); ok('apto vencido ayer: no entra', !e.permitido && e.motivos.some((m) => m.includes('apto físico venció')), j(e))
  sql(`UPDATE "Socios" SET "AptoFisicoVencimiento" = '${hoy}' WHERE "Id" = ${conApto.id}`)
  e = await porDni(conApto.dni); ok('apto que vence hoy: todavía entra', e.permitido, j(e))
  sql(`UPDATE "Asistencias" SET "FechaEntrada" = now() - interval '4 hours' WHERE "SocioId" = ${conApto.id} AND "FechaSalida" IS NULL`)
  await reqLector(lector, 'GET', '/acceso/ocupacion')
  r = await req(admin, 'GET', `/socios/${conApto.id}/asistencias`); const visita = (r.d.items ?? r.d)[0]
  ok('si no marcó la salida, se cierra sola', visita.fechaSalida !== null && visita.salidaAutomatica, msg(r))
  sql(`UPDATE "Asistencias" SET "FechaEntrada" = "FechaEntrada" - interval '1 day', "FechaSalida" = "FechaSalida" - interval '1 day' WHERE "SocioId" = ${contado.id}`)
  e = await porDni(contado.dni); ok('sin accesos al día siguiente: no entra', !e.permitido && e.motivos.some((m) => m.includes('accesos del plan')), j(e))
} else console.log('OMITIDA apto vencido, cierre automático y accesos agotados: no se encontró psql')

// ---------- QR ----------
// Juan (del seed) tiene su cuota impaga fuera de plazo.
r = await req(juan, 'GET', '/mi/qr'); ok('Juan ve en su app que está bloqueado', r.d.estado.permitido === false && /^LD1\./.test(r.d.token), msg(r))
e = await porQr(r.d.token); ok('su QR es válido pero no entra por la deuda', !e.permitido && e.socioNombre === 'Juan Prueba' && e.motivos.some((m) => m.includes('Cuota impaga')), j(e))
e = await porQr(r.d.token); ok('el mismo QR no sirve dos veces', !e.permitido && e.socioNombre === null, j(e))
let qr = (await req(juan, 'GET', '/mi/qr')).d.token
const partes = qr.split('.')
partes[1] = String(alDia.id)
e = await porQr(partes.join('.')); ok('QR cambiado para hacerse pasar por otro: no entra', !e.permitido && e.socioNombre === null, j(e))
// Uno nuevo: el anterior ya quedó usado y se rechazaría por eso.
const vencidoQr = (await req(juan, 'GET', '/mi/qr')).d.token.split('.'); vencidoQr[2] = String(Number(vencidoQr[2]) + 3600)
e = await porQr(vencidoQr.join('.')); ok('QR con el vencimiento estirado: no entra', !e.permitido && e.socioNombre === null, j(e))
const alDiaTok = await login(`caso${alDia.dni}@gym.local`, 'casoacceso1')
qr = (await req(alDiaTok, 'GET', '/mi/qr')).d.token
e = await porQr(qr); ok('con la cuota al día, el QR deja entrar', e.tipo === 'Entrada', j(e))
r = await req(alDiaTok, 'GET', '/mi/asistencias'); ok('el socio ve solo sus visitas', r.d.items.length === 2 && r.d.items.every((a) => a.socioId === alDia.id), msg(r))

// ---------- Ingreso manual ----------
const juanId = (await req(juan, 'GET', '/mi/perfil')).d.id
r = await req(admin, 'POST', `/acceso/manual/${juanId}`, { motivo: '' }); ok('manual sin motivo → 400', r.s === 400, msg(r))
r = await req(admin, 'POST', `/acceso/manual/${juanId}`, { motivo: 'Paga mañana' }); ok('el admin lo deja entrar igual', r.s === 200 && r.d.tipo === 'Entrada', msg(r))
r = await req(admin, 'POST', `/acceso/manual/${juanId}`, { motivo: 'otra vez' }); ok('manual dos veces → 400', r.s === 400, msg(r))
r = await req(admin, 'GET', `/historial?socioId=${juanId}`); ok('queda en el historial con el motivo', r.d.items.some((h) => h.accion === 'IngresoManual' && h.detalle.includes('Paga mañana') && h.detalle.includes('Cuota impaga')), msg(r))

// ---------- Registros ----------
r = await req(admin, 'GET', '/asistencias/rechazos'); const rechazos = j(r.d)
ok('los rechazos quedan registrados', rechazos.includes('Cuota impaga') && rechazos.includes('99999999'), msg(r))
r = await req(admin, 'GET', '/asistencias/concurrencia'); ok('concurrencia', r.s === 200 && r.d.celdas.length > 0, msg(r))
r = await req(admin, 'PATCH', `/dispositivos/${lectorId}/activo`, { activo: false })
r = await reqLector(lector, 'GET', '/acceso/ocupacion'); ok('lector desactivado → 401', r.s === 401, msg(r))

// Las pruebas que siguen parten del gimnasio con solo Juan y Ana: los casos se dan de baja y salen.
r = await req(admin, 'GET', '/asistencias/adentro')
for (const a of r.d.filter((x) => x.socioId !== juanId)) await req(admin, 'POST', `/asistencias/${a.id}/salida`)
for (let dni = 40000001; dni <= n; dni++) await req(admin, 'PATCH', `/socios/${(await buscar(dni)).id}/estado`, { estado: 'Inactivo' })

fin()
