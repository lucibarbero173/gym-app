// Fase 5: historial, notificaciones y alertas diarias.
import { API, CLAVE_ADMIN, CLAVE_DEV, dia, fin, hoy, login, msg, ok, req } from './comun.mjs'

const sufijo = String(Date.now()).slice(-7)

const admin = await login('admin@gym.local', CLAVE_ADMIN)
const carla = await login('profesor@gym.local', CLAVE_DEV)
const juan = await login('socio@gym.local', CLAVE_DEV)

// ---------- Historial: login del personal ----------
let r = await req(admin, 'GET', '/historial?entidad=Usuario&tamanioPagina=5')
ok('login del personal queda en el historial', r.s === 200 && r.d.items.some((h) => h.accion === 'Ingreso' && h.usuario && !h.detalle.includes('Administrador (Administrador)')), msg(r))
ok('login del socio NO queda', !r.d.items.some((h) => h.detalle.includes('(Socio)')))
r = await req(carla, 'GET', '/historial'); ok('profe no ve historial → 403', r.s === 403)
r = await req(admin, 'GET', '/historial/filtros'); ok('filtros: personal y entidades', r.s === 200 && r.d.usuarios.some((u) => u.rol === 'Profesor') && r.d.entidades.includes('Usuario'), JSON.stringify(r.d).slice(0, 200))
r = await req(admin, 'GET', `/historial?desde=${dia(1)}&hasta=${hoy}`); ok('desde > hasta → 400', r.s === 400, msg(r))
r = await req(admin, 'GET', `/historial?texto=sesion&desde=${hoy}&hasta=${hoy}`); ok('busca texto sin acentos (sesión)', r.s === 200 && r.d.items.length > 0)

// ---------- Plan con historial ----------
r = await req(admin, 'POST', '/planes', { nombre: 'Plan prueba F5 ' + sufijo, precio: 1000, duracionDias: 30, cantidadAccesos: null })
ok('crea plan', r.s === 201 || r.s === 200, msg(r)); const plan = r.d
r = await req(admin, 'PUT', `/planes/${plan.id}`, { nombre: plan.nombre, precio: 1500, duracionDias: 30, cantidadAccesos: null })
r = await req(admin, 'GET', `/historial?entidad=Plan&texto=${encodeURIComponent(plan.nombre)}`)
ok('alta y edición del plan en el historial', r.d.items.some((h) => h.accion === 'Alta') && r.d.items.some((h) => h.accion === 'Edicion' && h.detalle.includes('→')), r.d.items.map((h) => h.accion + ': ' + h.detalle).join(' | '))

// ---------- Datos para alertas ----------
const nac = `1995-${hoy.slice(5)}`
r = await req(admin, 'POST', '/socios', { nombre: 'Lucía', apellido: 'Alertas' + sufijo, dni: '9' + sufijo, email: `alertas${sufijo}@gym.local`, fechaNacimiento: nac, password: CLAVE_DEV })
ok('crea socia que cumple hoy', r.s === 201 || r.s === 200, msg(r)); const lucia = r.d
// Cuota que vence en 7 días, impaga y con el límite de pago vencido.
r = await req(admin, 'POST', `/socios/${lucia.id}/membresias`, { planId: plan.id, fechaInicio: dia(-22) }); ok('membresía que vence en 7 días', r.s === 201 || r.s === 200, msg(r))
r = await req(admin, 'POST', '/socios', { nombre: 'Tomás', apellido: 'Pago' + sufijo, dni: '8' + sufijo, email: `pago${sufijo}@gym.local`, password: CLAVE_DEV })
const tomas = r.d
// Empieza en 3 días (después del día 10, el límite es la fecha de inicio): recordatorio de pago a 3 días.
r = await req(admin, 'POST', `/socios/${tomas.id}/membresias`, { planId: plan.id, fechaInicio: dia(3) }); ok('membresía que empieza en 3 días', r.s === 201 || r.s === 200, msg(r))
// Carla le arma una rutina a Lucía (para el aviso de cumpleaños al profe).
const ej = (await req(carla, 'GET', '/ejercicios')).d
const ejercicios = Array.isArray(ej) ? ej : ej.items
r = await req(carla, 'POST', '/rutinas', { socioId: lucia.id, nombre: 'Prueba F5', objetivo: 'Hipertrofia', fechaInicio: hoy, fechaFin: null, dias: [{ nombre: 'A', diasSemana: ['Lunes'], ejercicios: [{ ejercicioId: ejercicios[0].id, series: 3, repeticionesMin: 10, repeticionesMax: 10, pesoSugerido: 10, descansoSegundos: 60 }] }] })
ok('Carla arma rutina a Lucía', r.s === 201 || r.s === 200, msg(r) + JSON.stringify(r.d?.errors ?? ''))

// ---------- Correr alertas ----------
r = await req(carla, 'POST', '/alertas/ejecutar'); ok('profe no corre alertas → 403', r.s === 403)
r = await req(admin, 'POST', '/alertas/ejecutar'); ok('corre alertas', r.s === 200 && !r.d.error && r.d.fin, JSON.stringify(r.d))
const generadas = r.d.generadas
r = await req(admin, 'POST', '/alertas/ejecutar'); ok('segunda corrida no duplica', r.s === 200 && r.d.generadas === 0, `generadas=${r.d.generadas} (primera ${generadas})`)
r = await req(admin, 'GET', '/alertas/ejecuciones'); ok('lista ejecuciones', r.s === 200 && r.d.length >= 2 && r.d[0].manual)

// Socia
const lucTok = await login(`alertas${sufijo}@gym.local`, CLAVE_DEV)
r = await req(lucTok, 'GET', '/notificaciones'); const nl = r.d.items
ok('socia: feliz cumple', nl.some((n) => n.tipo === 'Cumpleanios' && n.titulo.includes('Lucía')), nl.map((n) => n.titulo).join(' | '))
ok('socia: cuota vence en 7 días', nl.some((n) => n.tipo === 'CuotaPorVencer' && n.titulo.includes('7')))
const tomTok = await login(`pago${sufijo}@gym.local`, CLAVE_DEV)
r = await req(tomTok, 'GET', '/notificaciones'); ok('socio: recordatorio de pago', r.d.items.some((n) => n.tipo === 'RecordatorioPago' && n.mensaje.includes('$')), r.d.items.map((n) => n.mensaje).join(' | '))
// Profe
r = await req(carla, 'GET', '/notificaciones?tamanioPagina=50'); ok('profe: cumple de su alumna', r.d.items.some((n) => n.tipo === 'Cumpleanios' && n.titulo.includes('Lucía') && n.link === `/profesor/alumnos/${lucia.id}`), r.d.items.slice(0, 6).map((n) => n.titulo).join(' | '))
// Admin
r = await req(admin, 'GET', '/notificaciones?tamanioPagina=50'); const na = r.d.items
const resumen = (t) => na.find((n) => n.tipo === 'Resumen' && n.link?.includes(t))
ok('admin: resumen de cuotas por vencer', !!resumen('PorVencer') && resumen('PorVencer').mensaje.includes('Lucía'), resumen('PorVencer')?.titulo)
ok('admin: resumen de deuda', !!resumen('ConDeuda') && resumen('ConDeuda').mensaje.includes('Lucía'), resumen('ConDeuda')?.titulo)
ok('admin: cumpleaños', na.some((n) => n.tipo === 'Resumen' && n.titulo.startsWith('Cumpleaños') && n.mensaje.includes('Lucía')))
ok('admin: un solo resumen por tipo (no uno por socio)', na.filter((n) => n.link?.includes('PorVencer')).length === 1)
ok('admin no recibe avisos por socio de cuota', !na.some((n) => n.tipo === 'CuotaPorVencer'))
console.log('   admin:', na.slice(0, 8).map((n) => `[${n.titulo}] ${n.mensaje}`).join('\n          '))

// ---------- Leer ----------
r = await req(lucTok, 'GET', '/notificaciones/cantidad'); const antes = r.d.sinLeer; ok('cantidad sin leer', r.s === 200 && antes >= 2, String(antes))
r = await req(lucTok, 'PUT', `/notificaciones/${nl[0].id}/leida`); ok('marca leída', r.s === 204)
r = await req(lucTok, 'GET', '/notificaciones/cantidad'); ok('baja la cantidad', r.d.sinLeer === antes - 1)
r = await req(tomTok, 'PUT', `/notificaciones/${nl[1].id}/leida`); ok('no marca una ajena → 404', r.s === 404, msg(r))
r = await req(lucTok, 'GET', '/notificaciones?soloSinLeer=true'); ok('filtra sin leer', r.d.items.every((n) => !n.leida) && r.d.items.length === antes - 1)
r = await req(lucTok, 'PUT', '/notificaciones/leer-todas'); r = await req(lucTok, 'GET', '/notificaciones/cantidad'); ok('leer todas', r.d.sinLeer === 0)

// ---------- Apto: eventos ----------
const fd = new FormData(); fd.append('archivo', new File([Buffer.from('%PDF-1.4\n%prueba\n')], 'apto.pdf', { type: 'application/pdf' })); fd.append('vencimiento', dia(365))
let res = await fetch(API + '/mi/apto', { method: 'POST', headers: { Authorization: 'Bearer ' + lucTok }, body: fd }); ok('socia sube apto', res.status === 200, String(res.status))
r = await req(admin, 'GET', '/notificaciones?soloSinLeer=true&tamanioPagina=50'); const aviso = r.d.items.find((n) => n.tipo === 'AptoParaRevisar' && n.mensaje.includes('Lucía'))
ok('admin: aviso de apto para revisar', !!aviso, aviso?.mensaje)
const pend = (await req(admin, 'GET', '/aptos/pendientes')).d.find((p) => p.socioId === lucia.id)
r = await req(admin, 'PUT', `/aptos/${pend.id}/rechazar`, { motivo: 'No se lee la firma' }); ok('admin rechaza', r.s === 200, msg(r))
r = await req(admin, 'GET', '/notificaciones?soloSinLeer=true&tamanioPagina=50'); ok('el aviso de revisión queda resuelto', !r.d.items.some((n) => n.id === aviso.id))
r = await req(lucTok, 'GET', '/notificaciones'); ok('socia: le avisan el rechazo con motivo', r.d.items.some((n) => n.tipo === 'AptoRechazado' && n.mensaje.includes('firma')))

// ---------- Historial de la socia ----------
r = await req(admin, 'GET', `/historial?socioId=${lucia.id}`); ok('historial filtrado por socia', r.s === 200 && r.d.items.length >= 3 && r.d.items.every((h) => h.socioId === lucia.id), r.d.items.map((h) => h.accion).join(', '))

// Limpieza: el plan de prueba se da de baja.
await req(admin, 'PUT', `/planes/${plan.id}/activo`, { activo: false })

fin()
