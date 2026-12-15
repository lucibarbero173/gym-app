// Fase 8: equipamiento.
import { readFileSync } from 'node:fs'
import { CLAVE_ADMIN, CLAVE_DEV, FOTO, dia, fin, hoy, login, msg, ok, req } from './comun.mjs'

const suf = String(Date.now()).slice(-6)
const admin = await login('admin@gym.local', CLAVE_ADMIN)
const socio = await login('socio@gym.local', CLAVE_DEV)
const profe = await login('profesor@gym.local', CLAVE_DEV)
const E = '/equipamiento'
const base = (x = {}) => ({ nombre: `Cinta ${suf}`, categoria: 'Cardio', cantidad: 1, marca: 'FitLine', modelo: 'T', numeroSerie: `S-${suf}`, fechaCompra: dia(-30), precioCompra: 1000.5, garantiaHasta: dia(300), notas: null, ...x })
const gastosDe = async (texto) => (await req(admin, 'GET', `/gastos?desde=${dia(-400)}&hasta=${dia(20)}&texto=${encodeURIComponent(texto)}&incluirAnulados=true`)).d.items
let r

// Permisos
r = await req(null, 'GET', E); ok('sin login → 401', r.s === 401, msg(r))
for (const [m, p] of [['GET', E], ['GET', E + '/sala'], ['GET', E + '/resumen']]) { r = await req(socio, m, p); ok(`socio ${p} → 403`, r.s === 403, msg(r)) }
for (const [m, p, b] of [['GET', E], ['GET', E + '/1'], ['GET', E + '/fallas'], ['GET', E + '/tareas'], ['POST', E, { equipo: base() }], ['POST', E + '/tareas/1/realizado', { fecha: hoy }], ['PUT', E + '/fallas/1/resolver', { fecha: hoy, trabajo: 'x' }]]) { r = await req(profe, m, p, b); ok(`profe ${m} ${p} → 403`, r.s === 403, msg(r)) }

// Alta
r = await req(admin, 'POST', E, { equipo: base() }); const eq = r.d.equipo
ok('alta sin gasto por defecto', r.s === 201 && eq.estado === 'Operativa' && eq.compraEnGastos === false, msg(r))
ok('no cargó la compra en gastos', (await gastosDe(`Compra: Cinta ${suf}`)).length === 0)
r = await req(admin, 'POST', E, { equipo: base({ nombre: 'Otra', numeroSerie: `s-${suf}` }) }); ok('serie repetida → 400', r.s === 400, msg(r))
r = await req(admin, 'POST', E, { equipo: base({ numeroSerie: null, cantidad: 0 }) }); ok('cantidad 0 → 400', r.s === 400, msg(r))
r = await req(admin, 'POST', E, { equipo: base({ numeroSerie: null, fechaCompra: dia(2) }) }); ok('compra futura → 400', r.s === 400, msg(r))
r = await req(admin, 'POST', E, { equipo: base({ numeroSerie: null, garantiaHasta: dia(-60) }) }); ok('garantía antes de la compra → 400', r.s === 400, msg(r))
r = await req(admin, 'POST', E, { equipo: base({ numeroSerie: null, precioCompra: null }), cargarEnGastos: true, medioPago: 'Efectivo' }); ok('gasto sin precio → 400', r.s === 400, msg(r))
const nLote = `Colchonetas ${suf}`
r = await req(admin, 'POST', E, { equipo: base({ nombre: nLote, numeroSerie: null }), cargarEnGastos: true }); ok('gasto sin medio → 400', r.s === 400, msg(r))
r = await req(admin, 'GET', E); ok('el alta fallida no dejó el equipo', !r.d.some((e) => e.nombre === nLote), msg(r))
r = await req(admin, 'POST', E, { equipo: base({ nombre: nLote, categoria: 'Accesorios', numeroSerie: null, cantidad: 20 }), cargarEnGastos: true, medioPago: 'Efectivo' }); const lote = r.d.equipo
let g = await gastosDe(`Compra: ${nLote}`)
ok('compra cargada en Gastos/Equipamiento', r.s === 201 && lote.compraEnGastos && g.length === 1 && g[0].categoria === 'Equipamiento' && g[0].importe === 1000.5 && g[0].fecha === dia(-30), JSON.stringify(g))
r = await req(admin, 'PUT', `${E}/${eq.id}`, base({ notas: 'Nueva nota' })); ok('editar', r.s === 200 && r.d.equipo.notas === 'Nueva nota', msg(r))
r = await req(admin, 'GET', `${E}/999999`); ok('inexistente → 404', r.s === 404, msg(r))

// Fotos
const jpg = readFileSync(FOTO)
const foto = (c = jpg) => { const f = new FormData(); f.append('archivo', new File([c], 'f.jpg', { type: 'image/jpeg' })); return f }
r = await req(admin, 'POST', `${E}/${eq.id}/foto`, foto()); ok('subir foto', r.s === 204, msg(r))
r = await req(profe, 'GET', `${E}/${eq.id}/foto`); ok('profe ve la foto, sin caché', r.s === 200 && r.h.get('content-type') === 'image/jpeg' && r.h.get('cache-control').includes('no-store'), String(r.s))
r = await req(socio, 'GET', `${E}/${eq.id}/foto`); ok('socio no ve la foto', r.s === 403, String(r.s))
r = await req(admin, 'POST', `${E}/${eq.id}/foto`, foto(Buffer.from('no es imagen'))); ok('foto inválida → 400', r.s === 400, msg(r))

// Fallas
r = await req(profe, 'POST', `${E}/${eq.id}/fallas`, { descripcion: '  ', gravedad: 'Grave' }); ok('descripción vacía → 400', r.s === 400, msg(r))
r = await req(profe, 'POST', `${E}/${eq.id}/fallas`, { descripcion: 'x' }); ok('sin gravedad → 400', r.s === 400, msg(r))
r = await req(socio, 'POST', `${E}/${eq.id}/fallas`, { descripcion: 'x', gravedad: 'Leve' }); ok('socio no reporta → 403', r.s === 403, msg(r))
r = await req(profe, 'POST', `${E}/${eq.id}/fallas`, { descripcion: `Se frena ${suf}`, gravedad: 'Grave' }); const f1 = r.d.id; ok('profe reporta grave', r.s === 200 && f1 > 0, msg(r))
r = await req(profe, 'POST', `${E}/fallas/${f1}/foto`, foto()); ok('profe sube foto de su falla', r.s === 204, msg(r))
r = await req(admin, 'POST', `${E}/${eq.id}/fallas`, { descripcion: 'Ruido', gravedad: 'Leve' }); const f2 = r.d.id; ok('admin reporta leve', r.s === 200, msg(r))
r = await req(profe, 'POST', `${E}/fallas/${f2}/foto`, foto()); ok('profe no toca falla ajena → 403', r.s === 403, msg(r))
r = await req(admin, 'GET', `${E}/fallas/${f1}/foto`); ok('admin ve foto de la falla', r.s === 200, String(r.s))
r = await req(admin, 'GET', '/notificaciones?soloSinLeer=true&tamanio=50'); let avisos = r.d.items.filter((n) => n.tipo === 'FallaReportada' && n.link === `/admin/equipamiento/${eq.id}`)
ok('aviso solo de la del profe', avisos.length === 1 && avisos[0].titulo.includes('no se puede usar'), JSON.stringify(avisos))
r = await req(profe, 'GET', E + '/sala'); const enSala = r.d.find((e) => e.id === eq.id)
ok('sala: fuera de servicio y sin precios', enSala.estado === 'FueraDeServicio' && enSala.fallas.length === 2 && !JSON.stringify(r.d).match(/precio|costo/i), JSON.stringify(enSala))
r = await req(profe, 'POST', `${E}/${lote.id}/fallas`, { descripcion: '2 rotas', gravedad: 'Grave' }); const f3 = r.d.id
r = await req(admin, 'GET', `${E}/${lote.id}`); ok('lote con falla grave sigue en uso', r.d.equipo.estado === 'ConFalla', msg(r))
r = await req(admin, 'GET', E + '/fallas'); ok('abiertas: graves primero', r.d.length >= 3 && r.d.findIndex((f) => f.id === f2) > r.d.findIndex((f) => f.id === f1), msg(r))

// Reparación
r = await req(admin, 'PUT', `${E}/fallas/${f1}/reparacion`, { tecnico: 'Service SA' }); ok('a reparación', r.d.estado === 'EnReparacion' && r.d.tecnico === 'Service SA' && r.d.fechaReparacion === hoy, msg(r))
r = await req(admin, 'PUT', `${E}/fallas/${f1}/reparacion`, {}); ok('a reparación dos veces → 400', r.s === 400, msg(r))
r = await req(admin, 'GET', '/notificaciones?soloSinLeer=true&tamanio=50'); ok('el aviso queda leído', !r.d.items.some((n) => n.tipo === 'FallaReportada' && n.link === `/admin/equipamiento/${eq.id}`), msg(r))
r = await req(admin, 'PUT', `${E}/fallas/${f1}/resolver`, { fecha: dia(1), trabajo: 'x' }); ok('resolver a futuro → 400', r.s === 400, msg(r))
r = await req(admin, 'PUT', `${E}/fallas/${f1}/resolver`, { fecha: dia(-1), trabajo: 'x' }); ok('resolver antes del reporte → 400', r.s === 400, msg(r))
r = await req(admin, 'PUT', `${E}/fallas/${f1}/resolver`, { fecha: hoy, trabajo: 'x', costo: 500 }); ok('costo sin medio → 400', r.s === 400, msg(r))
r = await req(admin, 'GET', `${E}/${eq.id}`); ok('el error no la resolvió', r.d.equipo.estado === 'FueraDeServicio', msg(r))
const dos = await Promise.all([1, 2].map(() => req(admin, 'PUT', `${E}/fallas/${f1}/resolver`, { fecha: hoy, trabajo: 'Cambio de placa', costo: 500, medioPago: 'Tarjeta' })))
ok('doble clic: una sola resuelve', dos.map((x) => x.s).sort().join() === '200,400', dos.map(msg).join(' | '))
g = await gastosDe(`Reparación: Cinta ${suf}`)
ok('un solo gasto en Mantenimiento, con el técnico', g.length === 1 && g[0].categoria === 'Mantenimiento' && g[0].importe === 500 && g[0].proveedor === 'Service SA', JSON.stringify(g))
r = await req(admin, 'GET', `${E}/${eq.id}`); ok('queda la leve: con falla, gastado 500', r.d.equipo.estado === 'ConFalla' && r.d.gastoTotal === 500, msg(r))
r = await req(admin, 'PUT', `${E}/fallas/${f2}/resolver`, { fecha: hoy, trabajo: 'Ajuste', costo: 70, cargarEnGastos: false }); ok('resolver sin gasto', r.s === 200 && r.d.enGastos === false && r.d.costo === 70, msg(r))
ok('no sumó otro gasto', (await gastosDe(`Reparación: Cinta ${suf}`)).length === 1)
r = await req(admin, 'GET', `${E}/${eq.id}`); ok('sin fallas abiertas: operativa, 570', r.d.equipo.estado === 'Operativa' && r.d.gastoTotal === 570, msg(r))
await req(admin, 'PUT', `/gastos/${g[0].id}/anular`, { motivo: 'prueba' })
r = await req(admin, 'GET', `${E}/${eq.id}`); ok('anular el gasto baja el total de la ficha', r.d.gastoTotal === 70, msg(r))
r = await req(admin, 'GET', E + '/fallas?abiertas=false'); ok('resueltas', r.d.some((f) => f.id === f1), msg(r))

// Mantenimiento
r = await req(admin, 'POST', `${E}/${eq.id}/tareas`, { nombre: 'Lubricar', cadaDias: 30, proxima: dia(-3) }); const t = r.d
ok('crear tarea vencida', r.s === 200 && t.diasRestantes === -3 && t.ultima === null, msg(r))
r = await req(admin, 'POST', `${E}/${eq.id}/tareas`, { nombre: 'lubricar', cadaDias: 30, proxima: hoy }); ok('tarea repetida → 400', r.s === 400, msg(r))
r = await req(admin, 'POST', `${E}/${eq.id}/tareas`, { nombre: 'X', cadaDias: 0, proxima: hoy }); ok('frecuencia 0 → 400', r.s === 400, msg(r))
r = await req(admin, 'GET', E + '/resumen'); ok('resumen: vencido', r.d.mantenimientosVencidos >= 1, msg(r))
r = await req(admin, 'POST', '/alertas/ejecutar'); ok('corren las alertas', r.s === 200 && !r.d.error, msg(r))
r = await req(admin, 'GET', '/notificaciones?tamanio=50'); ok('resumen diario de mantenimiento', r.d.items.some((n) => n.tipo === 'Resumen' && /mantenimiento/.test(n.titulo) && n.mensaje.includes('Lubricar')), r.d.items.map((n) => n.titulo).join(' | '))
r = await req(admin, 'POST', `${E}/tareas/${t.id}/realizado`, { fecha: dia(1) }); ok('hecho a futuro → 400', r.s === 400, msg(r))
r = await req(admin, 'POST', `${E}/tareas/${t.id}/realizado`, { fecha: hoy, costo: 120, medioPago: 'Efectivo', tecnico: 'Pepe' }); ok('hecho: próxima en 30 días', r.s === 200 && r.d.proxima === dia(30) && r.d.ultima === hoy, msg(r))
ok('gasto del mantenimiento', (await gastosDe(`Lubricar: Cinta ${suf}`)).length === 1)
r = await req(admin, 'POST', `${E}/tareas/${t.id}/realizado`, { fecha: hoy }); ok('mismo día dos veces → 400', r.s === 400, msg(r))
r = await req(admin, 'POST', `${E}/tareas/${t.id}/realizado`, { fecha: dia(-20) }); ok('uno viejo no mueve la próxima', r.s === 200 && r.d.proxima === dia(30), msg(r))
r = await req(admin, 'PUT', `${E}/tareas/${t.id}`, { nombre: 'Lubricar', cadaDias: 15, proxima: dia(5), activa: false }); ok('desactivar tarea', r.d.activa === false, msg(r))
r = await req(admin, 'POST', `${E}/tareas/${t.id}/realizado`, { fecha: dia(-1) }); ok('tarea desactivada → 400', r.s === 400, msg(r))
r = await req(admin, 'GET', E + '/tareas'); ok('la lista no trae desactivadas', !r.d.some((x) => x.id === t.id), msg(r))

// Baja
r = await req(admin, 'PUT', `${E}/${lote.id}/baja`, { motivo: '' }); ok('baja sin motivo → 400', r.s === 400, msg(r))
r = await req(admin, 'PUT', `${E}/${lote.id}/baja`, { motivo: 'Vendidas' }); ok('baja', r.d.equipo.estado === 'DadaDeBaja' && r.d.equipo.fechaBaja === hoy, msg(r))
r = await req(admin, 'GET', E); ok('no está en uso', !r.d.some((e) => e.id === lote.id), msg(r))
r = await req(admin, 'GET', E + '?incluirBajas=true'); ok('está con las bajas', r.d.some((e) => e.id === lote.id), msg(r))
r = await req(admin, 'GET', E + '/fallas'); ok('sus fallas no figuran abiertas', !r.d.some((f) => f.id === f3), msg(r))
r = await req(profe, 'POST', `${E}/${lote.id}/fallas`, { descripcion: 'x', gravedad: 'Leve' }); ok('falla en equipo de baja → 400', r.s === 400, msg(r))
r = await req(admin, 'PUT', `${E}/${lote.id}/reactivar`, {}); ok('reactivar', r.d.equipo.estado === 'ConFalla', msg(r))
r = await req(admin, 'GET', '/historial?entidad=FallaEquipo&tamanioPagina=50'); ok('historial de fallas', r.d.items.some((h) => h.accion === 'Resolucion'), msg(r))

fin()
