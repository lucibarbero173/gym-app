// Versión con actividades: planes individuales y combinados, reparto del precio y rutinas opcionales.
// Arranca con la base que dejaron las pruebas anteriores: un gimnasio que ya funcionaba y se pasa a esta versión.
import { CLAVE_ADMIN, CLAVE_DEV, dia, fin, hoy, login, msg, ok, req } from './comun.mjs'

const admin = await login('admin@gym.local', CLAVE_ADMIN)
const carla = await login('profesor@gym.local', CLAVE_DEV)
const juan = await login('socio@gym.local', CLAVE_DEV)
let r
const yo = async (t) => (await req(t, 'GET', '/auth/me')).d
const numeros = async () => (await req(admin, 'GET', `/intelligence?mes=${hoy.slice(0, 7)}`)).d
const fila = (i, nombre) => i.actividades.find((a) => a.actividad === nombre) ?? { socios: 0, ingresos: 0 }
const cierra = (i) => Math.abs(i.actividades.reduce((t, a) => t + a.ingresos, 0) - i.finanzas.ingresos) < 0.005

// ---------- Antes de cargar actividades ----------
r = await yo(admin); ok('recién pasado: no se esconde nada', r.conActividades === true && r.usaRutinas === true)
const i0 = await numeros()
ok('lo anterior figura como "Sin actividad" y cierra con los ingresos', i0.actividades.length === 1 && i0.actividades[0].actividadId === null && cierra(i0), JSON.stringify(i0.actividades))

// ---------- Actividades ----------
for (const [quien, t] of [['socio', juan], ['profe', carla]]) { r = await req(t, 'GET', '/actividades'); ok(`${quien} no gestiona actividades (403)`, r.s === 403) }
r = await req(null, 'GET', '/actividades'); ok('sin login → 401', r.s === 401)
r = await req(admin, 'POST', '/actividades', { nombre: '  ', usaRutinas: false }); ok('actividad sin nombre → 400', r.s === 400, msg(r))
r = await req(admin, 'POST', '/actividades', { nombre: 'Spinning', usaRutinas: false }); const spinning = r.d; ok('crea actividad', r.s === 200 && spinning.activa, msg(r))
ok('si ninguna usa rutinas, el personal no las ve', (await yo(admin)).usaRutinas === false && (await yo(carla)).usaRutinas === false)
ok('el socio con una rutina activa la sigue viendo', (await yo(juan)).usaRutinas === true)
r = await req(admin, 'POST', '/actividades', { nombre: 'spinning', usaRutinas: false }); ok('repetida (sin importar mayúsculas) → 400', r.s === 400, msg(r))
const muscu = (await req(admin, 'POST', '/actividades', { nombre: 'Musculación', usaRutinas: true })).d
const boxeo = (await req(admin, 'POST', '/actividades', { nombre: 'Boxeo', usaRutinas: false })).d
ok('con una que las usa, el personal las ve', (await yo(admin)).usaRutinas === true)
r = await req(admin, 'PUT', `/actividades/${boxeo.id}`, { nombre: 'Boxeo libre', usaRutinas: false }); ok('edita', r.s === 200 && r.d.nombre === 'Boxeo libre', msg(r))
r = await req(admin, 'PUT', '/actividades/999999', { nombre: 'Nada', usaRutinas: false }); ok('inexistente → 404', r.s === 404)

// ---------- Planes ----------
const parte = (a, importe) => ({ actividadId: a.id, importe })
const plan = (nombre, precio, actividades, x = {}) => ({ nombre, precio, duracionDias: 30, cantidadAccesos: null, actividades, ...x })
r = await req(admin, 'POST', '/planes', plan('Sin nada', 1000)); ok('plan sin actividad → 400', r.s === 400, msg(r))
r = await req(admin, 'POST', '/planes', plan('Mal sumado', 50000, [parte(muscu, 35000), parte(boxeo, 10000)])); ok('si las partes no suman el precio → 400', r.s === 400, msg(r))
r = await req(admin, 'POST', '/planes', plan('Repetida', 2000, [parte(boxeo, 1000), parte(boxeo, 1000)])); ok('actividad repetida → 400', r.s === 400, msg(r))
r = await req(admin, 'POST', '/planes', plan('Negativa', 1000, [parte(muscu, 2000), parte(boxeo, -1000)])); ok('parte negativa → 400', r.s === 400, msg(r))
r = await req(admin, 'POST', '/planes', plan('Inexistente', 1000, [{ actividadId: 999999, importe: 1000 }])); ok('actividad inexistente → 404', r.s === 404, msg(r))
r = await req(admin, 'POST', '/planes', plan('Spinning 8 clases', 22000, [parte(spinning, 22000)], { cantidadAccesos: 8 })); const pSpin = r.d
ok('plan individual', r.s === 201 && pSpin.actividades.length === 1 && pSpin.actividades[0].nombre === 'Spinning', msg(r))
r = await req(admin, 'POST', '/planes', plan('Musculación + Boxeo', 50000, [parte(boxeo, 15000), parte(muscu, 35000)])); const combo = r.d
ok('plan combinado 35 + 15 = 50', r.s === 201 && combo.precio === 50000 && combo.actividades.map((a) => a.importe).join() === '35000,15000', msg(r))
r = await req(admin, 'GET', '/historial?entidad=Plan&texto=Boxeo'); ok('el reparto queda en el historial', r.d.items.some((h) => h.detalle.includes('Musculación') && h.detalle.includes('35.000')), msg(r))
r = await req(admin, 'PATCH', `/actividades/${boxeo.id}/activo`, { activo: false }); ok('no desactiva una actividad de un plan activo', r.s === 400 && JSON.stringify(r.d).includes('Musculación + Boxeo'), msg(r))
const gap = (await req(admin, 'POST', '/actividades', { nombre: 'GAP', usaRutinas: false })).d
r = await req(admin, 'PATCH', `/actividades/${gap.id}/activo`, { activo: false }); ok('desactiva una que no se usa', r.s === 200 && r.d.activa === false, msg(r))
r = await req(admin, 'POST', '/planes', plan('GAP', 1000, [parte(gap, 1000)])); ok('no arma planes con una desactivada', r.s === 400, msg(r))

// ---------- Cuotas ----------
let dni = 41000000
const alta = async (nombre, planId, precio) => {
  const email = `${nombre.toLowerCase()}.act@example.com`
  const s = (await req(admin, 'POST', '/socios', { nombre, apellido: 'Actividades', dni: String(dni++), email, password: 'clave12345' })).d
  const m = await req(admin, 'POST', `/socios/${s.id}/membresias`, { planId, precio })
  return { id: s.id, m: m.d, r: m, token: await login(email, 'clave12345') }
}
const caro = await alta('Carolina', combo.id)
ok('la cuota del combinado es una sola, con sus dos partes', caro.m.precio === 50000 && caro.m.actividades.map((a) => a.importe).join() === '35000,15000', msg(caro.r))
const desc = await alta('Descuento', combo.id, 40000.01)
ok('con descuento se reparte en proporción, sin perder centavos', desc.m.actividades.map((a) => a.importe).join() === '28000.01,12000', JSON.stringify(desc.m.actividades))
const spin = await alta('Spina', pSpin.id)
const gratis = await alta('Invitada', combo.id, 0); ok('cuota sin cargo', gratis.m.actividades.every((a) => a.importe === 0))
ok('el que hace solo spinning no ve rutinas', (await yo(spin.token)).usaRutinas === false)
ok('el del combinado con musculación sí', (await yo(caro.token)).usaRutinas === true)
r = await req(caro.token, 'GET', '/mi/membresias'); ok('el socio ve qué incluye su plan', r.d[0].actividades.map((a) => a.nombre).join(' + ') === 'Musculación + Boxeo libre', msg(r))
r = await req(admin, 'GET', `/socios/${caro.id}/acceso`); ok('una sola cuota habilita el ingreso', r.d.permitido === true, msg(r))

// ---------- Números ----------
const i1 = await numeros()
ok('el del combinado cuenta en las dos actividades', fila(i1, 'Musculación').socios === 3 && fila(i1, 'Boxeo libre').socios === 3 && fila(i1, 'Spinning').socios === 1, JSON.stringify(i1.actividades))
const pagar = (m, importe, x = {}) => req(admin, 'POST', `/membresias/${m.id}/pagos`, { importe, medioPago: 'Efectivo', pendiente: false, ...x })
await pagar(caro.m, 50000); await pagar(spin.m, 22000)
r = await pagar(desc.m, 10000.01); ok('pago parcial', r.s < 300, msg(r))
const i2 = await numeros()
ok('el pago se reparte: 35 y 15, más el parcial en proporción', fila(i2, 'Musculación').ingresos === 42000.01 && fila(i2, 'Boxeo libre').ingresos === 18000 && fila(i2, 'Spinning').ingresos === 22000, JSON.stringify(i2.actividades))
ok('la suma de las actividades da los ingresos del mes', cierra(i2), JSON.stringify(i2.finanzas.ingresos))

r = await req(admin, 'PUT', `/planes/${combo.id}`, plan(combo.nombre, 60000, [parte(muscu, 30000), parte(boxeo, 30000)])); ok('cambia el reparto del plan', r.s === 200 && r.d.precio === 60000, msg(r))
ok('cambiar el plan no toca los números anteriores', JSON.stringify((await numeros()).actividades) === JSON.stringify(i2.actividades))
r = await req(admin, 'GET', `/membresias/${caro.m.id}`); ok('ni la cuota ya cargada', r.d.actividades.map((a) => a.importe).join() === '35000,15000', msg(r))

// ---------- Pasar un plan viejo ----------
const cuotaJuan = (await req(juan, 'GET', '/mi/membresias')).d.find((m) => m.estado === 'Activa')
ok('la cuota vieja todavía no tiene actividad', cuotaJuan.actividades.length === 0)
const viejo = (await req(admin, 'GET', `/planes/${cuotaJuan.planId}`)).d
r = await req(admin, 'PUT', `/planes/${viejo.id}`, { ...viejo, actividades: [parte(muscu, viejo.precio)] }); ok('le pone actividad a un plan viejo', r.s === 200, msg(r))
r = (await req(juan, 'GET', '/mi/membresias')).d.find((m) => m.id === cuotaJuan.id)
ok('y se completan las cuotas que ya tenía', r.actividades.length === 1 && r.actividades[0].importe === cuotaJuan.precio, JSON.stringify(r.actividades))
const i3 = await numeros(); ok('los números siguen cerrando', cierra(i3) && i3.finanzas.ingresos === i2.finanzas.ingresos)
r = await req(admin, 'POST', `/socios/${caro.id}/membresias`, { planId: pSpin.id, fechaInicio: dia(5) }); ok('sigue siendo una sola cuota a la vez', r.s === 400, msg(r))

fin()
