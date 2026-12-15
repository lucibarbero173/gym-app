// Fase 7: gamificación.
import { CLAVE_ADMIN, CLAVE_DEV, dia, fin, hoy, login, msg, ok, req } from './comun.mjs'

const sufijo = String(Date.now()).slice(-6)

const admin = await login('admin@gym.local', CLAVE_ADMIN)
const juan = await login('socio@gym.local', CLAVE_DEV)
const carla = await login('profesor@gym.local', CLAVE_DEV)
let r = await req(admin, 'GET', '/socios?busqueda=30111222'); const juanId = (r.d.items ?? r.d)[0].id

// ---------- Puntos por visita y medalla ----------
r = await req(admin, 'POST', `/acceso/manual/${juanId}`, { motivo: 'Prueba de gamificación' })
ok('ingreso manual (o ya estaba adentro)', r.s === 200 || r.s === 400, msg(r))
r = await req(juan, 'GET', '/mi/logros'); const res1 = r.d
ok('resumen del socio', r.s === 200 && res1.saldo >= 30 && res1.puntosMes >= 30 && res1.medallasGanadas >= 1, JSON.stringify(res1).slice(0, 300))
ok('racha con meta propia (3 días)', res1.racha.metaDias === 3 && res1.racha.metaPropia === true && res1.racha.diasEstaSemana >= 1, JSON.stringify(res1.racha))
r = await req(juan, 'GET', '/mi/logros'); ok('procesar de nuevo no duplica', r.d.saldo === res1.saldo, `${res1.saldo} → ${r.d.saldo}`)
r = await req(juan, 'GET', '/mi/logros/movimientos'); const movs = r.d.items
ok('movimientos: visita y medalla', movs.some((m) => m.tipo === 'Asistencia' && m.puntos === 10) && movs.some((m) => m.tipo === 'Medalla' && m.descripcion.includes('Primer paso')), movs.map((m) => `${m.tipo}:${m.puntos}`).join(','))
ok('entrenamiento cuenta si vino ese día', movs.some((m) => m.tipo === 'Entrenamiento' && m.puntos === 5), movs.map((m) => m.tipo).join(','))
r = await req(juan, 'GET', '/mi/logros/medallas')
ok('medallas con progreso', r.s === 200 && r.d.length === 9 && r.d.find((m) => m.nombre === 'Primer paso').ganada === hoy && r.d.find((m) => m.nombre === '50 visitas').progreso >= 1, JSON.stringify(r.d.find((m) => m.nombre === '50 visitas')))
r = await req(juan, 'GET', '/notificaciones?soloSinLeer=true')
ok('aviso de medalla al socio', (r.d.items ?? []).some((n) => n.tipo === 'MedallaGanada'), (r.d.items ?? []).map((n) => n.tipo).join(','))

// ---------- Ranking ----------
r = await req(juan, 'GET', '/mi/logros/ranking')
ok('ranking: aparece con inicial', r.s === 200 && r.d.yo?.nombre === 'Juan P.' && r.d.filas.every((f) => f.socioId === 0), JSON.stringify(r.d).slice(0, 200))
r = await req(juan, 'PUT', '/mi/logros/ranking', { ocultar: true })
ok('ocultarse del ranking', r.s === 200 && r.d.oculto === true && r.d.yo === null && !r.d.filas.some((f) => f.esVos), msg(r))
r = await req(admin, 'GET', '/gamificacion/ranking'); ok('admin no lo ve si se ocultó', !r.d.filas.some((f) => f.socioId === juanId), msg(r))
r = await req(juan, 'PUT', '/mi/logros/ranking', { ocultar: false }); ok('vuelve al ranking', r.d.yo?.puesto >= 1, msg(r))
r = await req(admin, 'GET', '/gamificacion/ranking'); ok('admin ve nombre completo', r.d.filas.some((f) => f.socioId === juanId && f.nombre === 'Juan Prueba'), msg(r))
r = await req(juan, 'GET', '/mi/logros/ranking?mes=2099-01'); ok('mes futuro → 400', r.s === 400, msg(r))

// ---------- Premios y canjes ----------
const saldo0 = (await req(juan, 'GET', '/mi/logros')).d.saldo
r = await req(admin, 'POST', '/gamificacion/premios', { nombre: `Botella prueba ${sufijo}`, costoPuntos: 20, stock: 1 }); const botella = r.d
ok('admin crea premio', r.s === 200 && botella.stock === 1, msg(r))
r = await req(admin, 'POST', '/gamificacion/premios', { nombre: `Botella prueba ${sufijo}`, costoPuntos: 20 }); ok('nombre repetido → 400', r.s === 400, msg(r))
r = await req(admin, 'POST', '/gamificacion/premios', { nombre: `Viaje ${sufijo}`, costoPuntos: 99999 }); const caro = r.d
r = await req(juan, 'GET', '/mi/logros/premios'); ok('socio ve premios y saldo', r.d.saldo === saldo0 && r.d.premios.some((p) => p.id === botella.id), msg(r))
r = await req(juan, 'POST', '/mi/logros/canjes', { premioId: caro.id }); ok('sin puntos suficientes → 400', r.s === 400 && r.d.title.includes('Te faltan'), msg(r))
r = await req(juan, 'POST', '/mi/logros/canjes', { premioId: botella.id }); const c1 = r.d
ok('pide canje', r.s === 200 && c1.estado === 'Pendiente' && c1.puntos === 20, msg(r))
r = await req(juan, 'GET', '/mi/logros'); ok('descuenta puntos (no del ranking)', r.d.saldo === saldo0 - 20 && r.d.canjesPendientes === 1, `${saldo0} → ${r.d.saldo}`)
r = await req(juan, 'POST', '/mi/logros/canjes', { premioId: botella.id }); ok('sin stock → 400', r.s === 400 && r.d.title.includes('agotó'), msg(r))
r = await req(admin, 'GET', '/notificaciones?soloSinLeer=true'); ok('aviso al admin', (r.d.items ?? []).some((n) => n.tipo === 'CanjePedido'), msg(r))
r = await req(juan, 'POST', `/mi/logros/canjes/${c1.id}/cancelar`); ok('socio cancela su pedido', r.s === 200 && r.d.estado === 'Cancelado', msg(r))
r = await req(juan, 'GET', '/mi/logros'); ok('devuelve puntos', r.d.saldo === saldo0, String(r.d.saldo))
r = await req(admin, 'GET', '/gamificacion/premios'); ok('devuelve stock', r.d.find((p) => p.id === botella.id).stock === 1)
r = await req(juan, 'POST', '/mi/logros/canjes', { premioId: botella.id }); const c2 = r.d
r = await req(admin, 'POST', `/gamificacion/canjes/${c2.id}/entregar`); ok('admin entrega', r.s === 200 && r.d.estado === 'Entregado', msg(r))
r = await req(admin, 'POST', `/gamificacion/canjes/${c2.id}/cancelar`, { motivo: 'Me equivoqué' }); ok('cancelar entregado → 400', r.s === 400, msg(r))
r = await req(juan, 'GET', '/notificaciones?soloSinLeer=true'); ok('aviso de entrega al socio', (r.d.items ?? []).some((n) => n.tipo === 'CanjeEntregado'), msg(r))
r = await req(admin, 'POST', '/gamificacion/premios', { nombre: `Remera ${sufijo}`, costoPuntos: 5 }); const remera = r.d
r = await req(juan, 'POST', '/mi/logros/canjes', { premioId: remera.id }); const c3 = r.d
r = await req(admin, 'POST', `/gamificacion/canjes/${c3.id}/cancelar`, { motivo: '' }); ok('cancelar sin motivo → 400', r.s === 400, msg(r))
r = await req(admin, 'POST', `/gamificacion/canjes/${c3.id}/cancelar`, { motivo: 'No quedan talles' }); ok('admin cancela con motivo', r.s === 200 && r.d.motivoCancelacion === 'No quedan talles', msg(r))
r = await req(juan, 'GET', '/mi/logros/canjes'); ok('mis canjes', r.d.length >= 3 && r.d.some((c) => c.estado === 'Entregado'), msg(r))
r = await req(admin, 'GET', '/gamificacion/canjes?estado=Pendiente'); ok('admin filtra pendientes', r.s === 200 && r.d.every((c) => c.estado === 'Pendiente'), msg(r))

// ---------- Desafíos ----------
const antes = (await req(juan, 'GET', '/mi/logros')).d.saldo
r = await req(admin, 'POST', '/gamificacion/desafios', { nombre: `Vení hoy ${sufijo}`, tipo: 'Visitas', meta: 1, fechaInicio: hoy, fechaFin: dia(6), puntosPremio: 15 }); const des = r.d
ok('crea desafío y lo procesa', r.s === 200 && des.estado === 'EnCurso' && des.cumplidos >= 1, msg(r))
r = await req(juan, 'GET', '/mi/logros/desafios'); const mio = r.d.find((d) => d.id === des.id)
ok('socio lo ve cumplido', mio?.cumplido === hoy && mio.progreso === 1, JSON.stringify(mio))
r = await req(juan, 'GET', '/mi/logros'); ok('suma los puntos del desafío', r.d.saldo === antes + 15, `${antes} → ${r.d.saldo}`)
r = await req(admin, 'PUT', `/gamificacion/desafios/${des.id}`, { nombre: des.nombre, tipo: 'Visitas', meta: 3, fechaInicio: hoy, fechaFin: dia(6), puntosPremio: 15 })
ok('no cambia la meta si ya lo cumplieron → 400', r.s === 400, msg(r))
r = await req(admin, 'PUT', `/gamificacion/desafios/${des.id}`, { nombre: des.nombre + ' (extendido)', tipo: 'Visitas', meta: 1, fechaInicio: hoy, fechaFin: dia(10), puntosPremio: 15 })
ok('sí extiende el fin y renombra', r.s === 200 && r.d.fechaFin === dia(10), msg(r))
r = await req(admin, 'GET', `/gamificacion/desafios/${des.id}/cumplidos`); ok('lista de quienes lo cumplieron', r.d.some((c) => c.socioId === juanId), msg(r))
r = await req(admin, 'POST', '/gamificacion/desafios', { nombre: 'Mal', tipo: 'Visitas', meta: 10, fechaInicio: hoy, fechaFin: dia(3), puntosPremio: 5 }); ok('meta mayor que los días → 400', r.s === 400, msg(r))
r = await req(admin, 'POST', '/gamificacion/desafios', { nombre: 'Mal', tipo: 'Visitas', meta: 1, fechaInicio: dia(3), fechaFin: dia(1), puntosPremio: 5 }); ok('fin antes del inicio → 400', r.s === 400, msg(r))
r = await req(admin, 'POST', '/gamificacion/desafios', { nombre: `Próximo ${sufijo}`, tipo: 'Entrenamientos', meta: 2, fechaInicio: dia(2), fechaFin: dia(9), puntosPremio: 5 })
ok('desafío futuro', r.s === 200 && r.d.estado === 'Proximo' && r.d.cumplidos === 0, msg(r))

// ---------- Medallas ----------
r = await req(admin, 'GET', '/gamificacion/medallas'); ok('catálogo de medallas', r.s === 200 && r.d.length >= 9 && r.d.find((m) => m.nombre === 'Primer paso').ganadas >= 1, msg(r))
const mes = r.d.find((m) => m.tipo === 'AsistenciasMes')
r = await req(admin, 'POST', '/gamificacion/medallas', { tipo: 'AsistenciasMes', nombre: `Otra ${sufijo}`, descripcion: 'x', umbral: mes.umbral, puntos: 5 }); ok('mismo tipo y umbral → 400', r.s === 400, msg(r))
r = await req(admin, 'PUT', `/gamificacion/medallas/${mes.id}`, { ...mes, tipo: 'RachaSemanas' }); ok('no cambia el tipo → 400', r.s === 400, msg(r))
r = await req(admin, 'PUT', `/gamificacion/medallas/${mes.id}`, { ...mes, umbral: 15, puntos: 70 }); ok('edita umbral y puntos', r.s === 200 && r.d.umbral === 15 && r.d.puntos === 70, msg(r))
r = await req(admin, 'PUT', `/gamificacion/medallas/${mes.id}`, { ...mes }); ok('vuelve a dejarla como estaba', r.s === 200 && r.d.umbral === mes.umbral)
r = await req(admin, 'GET', '/historial?entidad=Medalla'); ok('cambios en el historial', (r.d.items ?? []).length >= 2, msg(r))

// ---------- Permisos ----------
r = await req(juan, 'GET', '/gamificacion/medallas'); ok('socio no entra a la config → 403', r.s === 403, String(r.s))
r = await req(carla, 'GET', '/gamificacion/canjes'); ok('profe no ve canjes → 403', r.s === 403, String(r.s))
r = await req(carla, 'GET', `/alumnos/${juanId}/logros`); ok('profe ve racha y medallas sin puntos', r.s === 200 && r.d.saldo === null && r.d.medallas.length >= 1, msg(r))
r = await req(admin, 'GET', `/socios/${juanId}/logros`); ok('admin ve puntos en la ficha', r.s === 200 && r.d.saldo >= 0 && r.d.puntosMes > 0, msg(r))
r = await req(carla, 'GET', '/mi/logros'); ok('profe no tiene /mi/logros → 403', r.s === 403, String(r.s))

fin()
