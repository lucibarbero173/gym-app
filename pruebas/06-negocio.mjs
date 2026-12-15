// Fase 6: gastos, Gym Intelligence y riesgo de abandono.
import { API, CLAVE_ADMIN, CLAVE_DEV, dia, fin, hoy, login, msg, ok, req } from './comun.mjs'

const [A, M] = hoy.split('-').map(Number)
const mesAnt = M === 1 ? [A - 1, 12] : [A, M - 1]
const pad = (n) => String(n).padStart(2, '0')
const fechaAnt = (d) => `${mesAnt[0]}-${pad(mesAnt[1])}-${pad(d)}`
const inicioMes = `${A}-${pad(M)}-01`
const sufijo = String(Date.now()).slice(-6)

const admin = await login('admin@gym.local', CLAVE_ADMIN)
const carla = await login('profesor@gym.local', CLAVE_DEV)

// ---------- Categorías ----------
let r = await req(admin, 'GET', '/gastos/categorias'); ok('categorías iniciales', r.s === 200 && r.d.some((c) => c.nombre === 'Alquiler') && r.d.length >= 9, String(r.d.length))
const cat = Object.fromEntries(r.d.map((c) => [c.nombre, c.id]))
r = await req(carla, 'GET', '/gastos/categorias'); ok('profe no ve gastos → 403', r.s === 403)
r = await req(admin, 'POST', '/gastos/categorias', { nombre: 'alquiler' }); ok('categoría repetida (sin importar mayúsculas) → 400', r.s === 400, msg(r))
r = await req(admin, 'POST', '/gastos/categorias', { nombre: 'Prueba F6 ' + sufijo }); ok('crea categoría (la secuencia sigue después de las iniciales)', r.s === 200 && r.d.id > 9, msg(r)); const catNueva = r.d
r = await req(admin, 'PUT', `/gastos/categorias/${catNueva.id}`, { nombre: catNueva.nombre, activa: false }); ok('desactiva categoría', r.s === 200 && !r.d.activa)
r = await req(admin, 'POST', '/gastos', { fecha: hoy, categoriaId: catNueva.id, descripcion: 'x', importe: 10, medioPago: 'Efectivo', esFijo: false }); ok('no deja usar una categoría desactivada', r.s === 400, msg(r))

// ---------- Gastos ----------
r = await req(admin, 'POST', '/gastos', { fecha: hoy, categoriaId: cat.Limpieza, descripcion: '', importe: 0, medioPago: 'Efectivo', esFijo: false }); ok('validación → 400', r.s === 400, msg(r))
r = await req(admin, 'POST', '/gastos', { fecha: '2099-01-01', categoriaId: cat.Limpieza, descripcion: 'Futuro', importe: 10, medioPago: 'Efectivo', esFijo: false }); ok('fecha muy futura → 400 por campo', r.s === 400 && r.d.errors?.fecha, msg(r))
// Fijos del mes anterior (con un nombre único para no chocar con corridas previas).
const alquiler = 'Alquiler local ' + sufijo, sueldo = 'Sueldo Carla ' + sufijo
r = await req(admin, 'POST', '/gastos', { fecha: fechaAnt(5), categoriaId: cat.Alquiler, descripcion: alquiler, importe: 30000, medioPago: 'Transferencia', proveedor: 'Inmobiliaria Sur', esFijo: true }); ok('crea gasto fijo del mes anterior', r.s === 201, msg(r)); const gAlq = r.d
r = await req(admin, 'POST', '/gastos', { fecha: fechaAnt(31 > 28 ? 28 : 28), categoriaId: cat.Sueldos, descripcion: sueldo, importe: 20000, medioPago: 'Transferencia', esFijo: true }); ok('crea otro fijo', r.s === 201)
r = await req(admin, 'POST', '/gastos', { fecha: hoy, categoriaId: cat.Limpieza, descripcion: 'Artículos de limpieza ' + sufijo, importe: 1500.555, medioPago: 'Efectivo', esFijo: false }); ok('crea gasto variable (redondea)', r.s === 201 && r.d.importe === 1500.56, msg(r)); const gVar = r.d
r = await req(admin, 'PUT', `/gastos/${gVar.id}`, { fecha: hoy, categoriaId: cat.Limpieza, descripcion: 'Artículos de limpieza ' + sufijo, importe: 1600, medioPago: 'MercadoPago', esFijo: false }); ok('edita', r.s === 200 && r.d.importe === 1600 && r.d.medioPago === 'MercadoPago')

// Comprobante
const fd = new FormData(); fd.append('archivo', new File([Buffer.from('%PDF-1.4\n%factura\n')], 'f.pdf', { type: 'application/pdf' }))
let res = await fetch(`${API}/gastos/${gVar.id}/comprobante`, { method: 'POST', headers: { Authorization: 'Bearer ' + admin }, body: fd }); const conComp = await res.json()
ok('sube comprobante PDF', res.status === 200 && conComp.tieneComprobante && conComp.comprobanteEsPdf, String(res.status))
res = await fetch(`${API}/gastos/${gVar.id}/comprobante`, { headers: { Authorization: 'Bearer ' + admin } }); ok('descarga comprobante privado', res.status === 200 && res.headers.get('cache-control')?.includes('no-store'))
const fd2 = new FormData(); fd2.append('archivo', new File([Buffer.from('hola')], 'x.txt', { type: 'text/plain' }))
res = await fetch(`${API}/gastos/${gVar.id}/comprobante`, { method: 'POST', headers: { Authorization: 'Bearer ' + admin }, body: fd2 }); ok('rechaza archivo que no es PDF ni foto', res.status === 400)

// Fijos pendientes
r = await req(admin, 'GET', `/gastos/fijos/${A}/${M}`); const prop = r.d.filter((p) => p.descripcion.endsWith(sufijo))
ok('propone los 2 fijos del mes anterior', r.s === 200 && prop.length === 2 && prop.find((p) => p.descripcion === alquiler)?.importeAnterior === 30000, JSON.stringify(prop).slice(0, 200))
const pa = prop.find((p) => p.descripcion === alquiler)
ok('fecha propuesta: mismo día en este mes', pa.fechaPropuesta === `${A}-${pad(M)}-05`, pa.fechaPropuesta)
r = await req(admin, 'POST', `/gastos/fijos/${A}/${M}`, { gastos: [{ origenId: pa.origenId, fecha: fechaAnt(5), importe: 33000 }] }); ok('fecha fuera del mes → 400', r.s === 400, msg(r))
r = await req(admin, 'POST', `/gastos/fijos/${A}/${M}`, { gastos: [{ origenId: pa.origenId, fecha: pa.fechaPropuesta, importe: 33000 }] }); ok('carga el alquiler con importe actualizado', r.s === 200 && r.d[0].importe === 33000 && r.d[0].esFijo, msg(r))
r = await req(admin, 'GET', `/gastos/fijos/${A}/${M}`); ok('ya no lo propone (queda el sueldo)', r.d.filter((p) => p.descripcion.endsWith(sufijo)).length === 1)
r = await req(admin, 'POST', `/gastos/fijos/${A}/${M}`, { gastos: [{ origenId: pa.origenId, fecha: pa.fechaPropuesta, importe: 33000 }] }); ok('no lo deja cargar dos veces → 400', r.s === 400, msg(r))

// Anular y listar
r = await req(admin, 'PUT', `/gastos/${gAlq.id}/anular`, { motivo: '' }); ok('anular sin motivo → 400', r.s === 400)
r = await req(admin, 'GET', `/gastos?desde=${fechaAnt(1)}&hasta=${hoy}&texto=${sufijo}`)
ok('lista con total y por categoría', r.s === 200 && r.d.items.length === 4 && r.d.total === 30000 + 20000 + 1600 + 33000, `${r.d.items?.length} items, total ${r.d.total}`)
r = await req(admin, 'PUT', `/gastos/${gAlq.id}/anular`, { motivo: 'Cargado dos veces' }); ok('anula', r.s === 200 && r.d.estado === 'Anulado')
r = await req(admin, 'PUT', `/gastos/${gAlq.id}`, { fecha: fechaAnt(5), categoriaId: cat.Alquiler, descripcion: alquiler, importe: 1, medioPago: 'Efectivo', esFijo: true }); ok('no edita un anulado → 400', r.s === 400)
r = await req(admin, 'GET', `/gastos?desde=${fechaAnt(1)}&hasta=${hoy}&texto=${sufijo}`); ok('el anulado no suma ni aparece', r.d.items.length === 3 && r.d.total === 20000 + 1600 + 33000, String(r.d.total))
r = await req(admin, 'GET', `/gastos?desde=${fechaAnt(1)}&hasta=${hoy}&texto=${sufijo}&incluirAnulados=true`); ok('con anulados los muestra (sin sumarlos)', r.d.items.length === 4 && r.d.total === 54600)
r = await req(admin, 'GET', `/gastos?desde=${hoy}&hasta=${fechaAnt(1)}`); ok('desde > hasta → 400', r.s === 400)
r = await req(admin, 'GET', `/historial?entidad=Gasto&texto=${sufijo}`); ok('gastos en el historial', r.d.items.some((h) => h.accion === 'Anulacion') && r.d.items.some((h) => h.accion === 'Edicion' && h.detalle.includes('→')), r.d.items.map((h) => h.accion).join(', '))

// ---------- Intelligence ----------
r = await req(admin, 'GET', '/intelligence'); const it = r.d
ok('intelligence del mes actual', r.s === 200 && it.esMesActual && it.finanzas.proyeccion, msg(r))
console.log('   socios:', JSON.stringify({ ...it.socios, detalleBajas: it.socios.detalleBajas.length }))
console.log('   finanzas:', JSON.stringify({ ...it.finanzas, gastosPorCategoria: it.finanzas.gastosPorCategoria.length }))
console.log('   uso:', JSON.stringify(it.uso)); console.log('   profes:', JSON.stringify(it.profesores)); console.log('   riesgo:', it.riesgo.alto, 'alto,', it.riesgo.medio, 'medio')
ok('gastos del mes incluyen los cargados', it.finanzas.gastos >= 33000 + 1600 && it.finanzas.gastosPorCategoria.some((c) => c.categoria === 'Alquiler'))
ok('resultado = ingresos - gastos', Math.abs(it.finanzas.resultado - (it.finanzas.ingresos - it.finanzas.gastos)) < 0.01)
ok('proyección >= cobrado', it.finanzas.proyeccion.total >= it.finanzas.proyeccion.cobrado)
ok('profe con más alumnos', it.profesores.length > 0 && it.profesores[0].alumnos >= (it.profesores[1]?.alumnos ?? 0))
r = await req(admin, 'GET', `/intelligence?mes=${mesAnt[0]}-${pad(mesAnt[1])}`); ok('mes anterior: sin proyección', r.s === 200 && !r.d.esMesActual && r.d.finanzas.proyeccion === null && r.d.finanzas.gastos >= 20000, msg(r))
r = await req(admin, 'GET', '/intelligence?mes=2099-01'); ok('mes futuro → 400', r.s === 400)
r = await req(admin, 'GET', '/intelligence?mes=hola'); ok('mes mal escrito → 400', r.s === 400)
r = await req(admin, 'GET', '/intelligence/serie?meses=12'); ok('serie de 12 meses', r.s === 200 && r.d.length === 12 && r.d.at(-1).mes === `${A}-${pad(M)}`, msg(r))
r = await req(carla, 'GET', '/intelligence'); ok('profe no ve intelligence → 403', r.s === 403)

// ---------- Riesgo ----------
r = await req(admin, 'GET', '/riesgo'); ok('lista de riesgo ordenada', r.s === 200 && r.d.every((x, i, a) => i === 0 || a[i - 1].puntaje >= x.puntaje), msg(r))
console.log('   riesgo:', r.d.map((x) => `${x.nombre} ${x.puntaje} ${x.nivel} [${x.motivos.join(' | ')}]`).join('\n           '))
ok('cada uno con nivel y motivos coherentes', r.d.every((x) => (x.puntaje === 0) === (x.motivos.length === 0)))
const juan = (await req(admin, 'GET', '/socios?busqueda=Juan')).d.items[0]
r = await req(admin, 'GET', `/socios/${juan.id}/riesgo`); ok('riesgo de un socio', r.s === 200 && r.d.socioId === juan.id, JSON.stringify(r.d))
r = await req(admin, 'GET', '/socios/999999/riesgo'); ok('socio inexistente → 404', r.s === 404)

// ---------- Baja por inactivo y alerta de riesgo ----------
r = await req(admin, 'POST', '/socios', { nombre: 'Baja', apellido: 'Prueba' + sufijo, dni: '7' + sufijo + '1', email: `baja${sufijo}@gym.local`, password: CLAVE_DEV }); const baja = r.d
const antes = (await req(admin, 'GET', '/intelligence')).d.socios.bajas
r = await req(admin, 'PATCH', `/socios/${baja.id}/estado`, { estado: 'Inactivo', motivo: 'Se mudó' }); ok('pasa a inactivo', r.s === 200, msg(r))
r = await req(admin, 'GET', '/intelligence'); ok('cuenta como baja del mes', r.d.socios.bajas === antes + 1 && r.d.socios.detalleBajas.some((b) => b.id === baja.id && b.detalle.includes('inactivo')), JSON.stringify(r.d.socios.detalleBajas))
// Riesgo medio: cuota vencida hace 16 días, sin renovar y sin pagar (25 + 10 = 35).
r = await req(admin, 'POST', '/socios', { nombre: 'Riesgo', apellido: 'Medio' + sufijo, dni: '6' + sufijo + '2', email: `riesgo${sufijo}@gym.local`, password: CLAVE_DEV }); const rm = r.d
const plan30 = (await req(admin, 'GET', '/planes')).d.find((p) => p.duracionDias === 30 && p.activo)
r = await req(admin, 'POST', `/socios/${rm.id}/membresias`, { planId: plan30.id, fechaInicio: dia(-45) }); ok('membresía vencida hace 16 días', r.s === 201, msg(r))
r = await req(admin, 'GET', `/socios/${rm.id}/riesgo`); ok('riesgo medio con sus motivos', r.d.nivel === 'Medio' && r.d.puntaje === 35 && r.d.motivos.some((m) => m.includes('No renovó')) && r.d.motivos.some((m) => m.startsWith('Debe')), JSON.stringify(r.d))
r = await req(admin, 'GET', `/socios/${baja.id}/riesgo`); ok('un inactivo no se evalúa', r.d.puntaje === 0 && r.d.motivos[0].includes('inactivo'), JSON.stringify(r.d.motivos))
r = await req(admin, 'POST', '/alertas/ejecutar'); ok('alertas corren con riesgo', r.s === 200 && !r.d.error, JSON.stringify(r.d))
const altos = (await req(admin, 'GET', '/riesgo')).d.filter((x) => x.nivel === 'Alto')
r = await req(admin, 'GET', '/notificaciones?tamanioPagina=50'); const avisoRiesgo = r.d.items.find((n) => n.titulo.includes('riesgo alto'))
ok(altos.length ? 'aviso de riesgo alto al admin' : 'sin socios en riesgo alto: no hay aviso', altos.length ? !!avisoRiesgo && altos.every((a) => a.riesgoAltoDesde) : !avisoRiesgo, avisoRiesgo?.mensaje)
r = await req(carla, 'GET', '/notificaciones?tamanioPagina=50'); ok('el profe no recibe avisos de riesgo', !r.d.items.some((n) => n.titulo.includes('riesgo')))
r = await req(admin, 'POST', '/alertas/ejecutar'); ok('segunda corrida no repite', r.d.generadas === 0, String(r.d.generadas))

fin()
