// Fase 1: login, permisos, socios, planes, membresías y pagos.
import { CLAVE_ADMIN, CLAVE_DEV, dia, fin, hoy, iniciarSesion, login, msg, ok, req } from './comun.mjs'

let r

// ---------- Login y permisos ----------
r = await iniciarSesion('admin@gym.local', CLAVE_ADMIN)
ok('login del admin', r.s === 200 && r.d.usuario.rol === 'Administrador' && r.d.token.length > 50, msg(r))
const admin = r.d.token
r = await iniciarSesion('admin@gym.local', 'ClaveEquivocada1')
ok('contraseña equivocada no entra', r.s >= 400 && r.s < 500 && !r.d.token, msg(r))
const claveMala = JSON.stringify(r.d.title)
r = await iniciarSesion('nadie@gym.local', 'ClaveEquivocada1')
ok('no revela si el email existe', JSON.stringify(r.d.title) === claveMala, msg(r))
const juan = await login('socio@gym.local', CLAVE_DEV)
const carla = await login('profesor@gym.local', CLAVE_DEV)

for (const ruta of ['/socios', '/planes', '/pagos', '/membresias?situacion=ConDeuda', '/resumen', '/gastos/categorias']) {
  r = await req(null, 'GET', ruta); ok(`sin login → 401 en ${ruta}`, r.s === 401, msg(r))
  r = await req(juan, 'GET', ruta); ok(`socio → 403 en ${ruta}`, r.s === 403, msg(r))
  r = await req(carla, 'GET', ruta); ok(`profe → 403 en ${ruta}`, r.s === 403, msg(r))
}

// ---------- Versión sin actividades ----------
r = await req(admin, 'GET', '/auth/me'); ok('versión gimnasio: sin actividades y con rutinas', r.d.conActividades === false && r.d.usaRutinas === true, msg(r))
r = await req(admin, 'GET', '/actividades'); ok('versión gimnasio: no hay actividades → 404', r.s === 404, msg(r))

// ---------- Socios ----------
const ana = {
  nombre: 'Ana', apellido: 'Gómez', dni: '35999888', email: 'Ana@Example.com', telefono: '11 4444',
  contactoEmergencia: { nombre: 'Pedro', telefono: '11 3333', vinculo: 'Padre' }, password: 'anagomez1',
}
r = await req(admin, 'POST', '/socios', ana); ok('alta de socio', r.s === 201 && r.d.estado === 'Activo' && r.d.emailConfirmado === false, msg(r))
const anaId = r.d.id
r = await req(admin, 'POST', '/socios', { ...ana, email: 'otra@example.com' }); ok('DNI repetido → 400', r.s === 400, msg(r))
r = await req(admin, 'POST', '/socios', { ...ana, dni: '35123456', email: 'ana@example.com' }); ok('email repetido (sin importar mayúsculas) → 400', r.s === 400, msg(r))
r = await req(admin, 'POST', '/socios', { ...ana, dni: '35.123', email: 'x@example.com' }); ok('DNI con puntos → 400', r.s === 400, msg(r))
r = await req(admin, 'POST', '/socios', { ...ana, dni: '35123456', email: 'no-es-email' }); ok('email inválido → 400', r.s === 400, msg(r))
r = await req(admin, 'GET', '/socios?busqueda=gomez')
ok('busca sin acentos y los rechazados no quedaron', (r.d.items ?? r.d).length === 1 && (r.d.items ?? r.d)[0].id === anaId, msg(r))
r = await req(admin, 'GET', '/socios/999999'); ok('socio inexistente → 404', r.s === 404, msg(r))
const anaTok = await login('ana@example.com', 'anagomez1')
ok('el socio nuevo puede entrar', !!anaTok)

// ---------- Planes ----------
const plan = (x) => ({ nombre: 'Plan prueba', precio: 10000, duracionDias: 30, cantidadAccesos: null, ...x })
r = await req(admin, 'POST', '/planes', plan({ duracionDias: 0 })); ok('plan de 0 días → 400', r.s === 400, msg(r))
r = await req(admin, 'POST', '/planes', plan({ precio: -1 })); ok('precio negativo → 400', r.s === 400, msg(r))
r = await req(admin, 'POST', '/planes', plan()); const mensual = r.d; ok('alta de plan', r.s < 300 && mensual.activo, msg(r))
r = await req(admin, 'POST', '/planes', plan({ nombre: 'Plan dado de baja' })); const viejo = r.d
r = await req(admin, 'PATCH', `/planes/${viejo.id}/activo`, { activo: false }); ok('desactivar plan', r.s === 200 && r.d.activo === false, msg(r))

// ---------- Membresías ----------
r = await req(admin, 'POST', `/socios/${anaId}/membresias`, { planId: viejo.id }); ok('plan desactivado → 400', r.s === 400, msg(r))
r = await req(admin, 'POST', `/socios/${anaId}/membresias`, { planId: mensual.id }); const cuota = r.d
ok('cuota de 30 días desde hoy', cuota.fechaInicio === hoy && cuota.fechaVencimiento === dia(29), msg(r))
ok('copia el precio y arranca debiendo todo', cuota.precio === 10000 && cuota.saldo === 10000 && cuota.situacion === 'Vigente', msg(r))
r = await req(admin, 'POST', `/socios/${anaId}/membresias`, { planId: mensual.id, fechaInicio: dia(10) }); ok('cuota superpuesta → 400', r.s === 400, msg(r))
r = await req(admin, 'POST', `/socios/${anaId}/membresias`, { planId: mensual.id, precio: 8000 }); const renovacion = r.d
ok('la renovación empieza al día siguiente del vencimiento', renovacion.fechaInicio === dia(30) && renovacion.fechaVencimiento === dia(59), msg(r))
ok('precio con descuento', renovacion.precio === 8000 && renovacion.situacion === 'Futura', msg(r))
await req(admin, 'PUT', `/planes/${mensual.id}`, plan({ precio: 99000 }))
r = await req(admin, 'GET', `/membresias/${cuota.id}`); ok('cambiar el precio del plan no toca las cuotas viejas', r.d.precio === 10000, msg(r))

// ---------- Pagos ----------
const pagar = (importe, pendiente = false, id = cuota.id) => req(admin, 'POST', `/membresias/${id}/pagos`, { importe, medioPago: pendiente ? 'Transferencia' : 'Efectivo', pendiente })
const saldo = async () => (await req(admin, 'GET', `/membresias/${cuota.id}`)).d
r = await pagar(10001); ok('pagar de más → 400', r.s === 400, msg(r))
r = await pagar(0); ok('pagar 0 → 400', r.s === 400, msg(r))
r = await pagar(4000); ok('pago parcial', r.s < 300 && r.d.estado === 'Pagado', msg(r)); const parcial = r.d
ok('el saldo baja', (await saldo()).saldo === 6000)
r = await pagar(6000, true); const pendiente = r.d; let c = await saldo()
ok('un pago pendiente no baja el saldo', pendiente.estado === 'Pendiente' && c.saldo === 6000 && c.pendienteDeConfirmar === 6000, JSON.stringify(c))
r = await pagar(1); ok('con un pendiente por el total no se cobra dos veces', r.s === 400, msg(r))
r = await req(admin, 'GET', '/membresias?situacion=ConDeuda'); ok('figura con deuda', r.d.some((m) => m.id === cuota.id), msg(r))
r = await req(admin, 'PATCH', `/pagos/${pendiente.id}/confirmar`); ok('confirmar el pago', r.s === 200 && r.d.estado === 'Pagado', msg(r))
ok('saldo en cero', (await saldo()).saldo === 0)
r = await req(admin, 'GET', '/membresias?situacion=ConDeuda'); ok('ya no figura con deuda', !r.d.some((m) => m.id === cuota.id), msg(r))
r = await req(admin, 'PATCH', `/pagos/${pendiente.id}/confirmar`); ok('confirmar dos veces → 400', r.s === 400, msg(r))
r = await req(admin, 'GET', '/pagos'); ok('total cobrado del mes', r.d.totalCobrado === 10000 && r.d.totalPendiente === 0, msg(r))
r = await req(admin, 'PATCH', `/membresias/${cuota.id}/cancelar`); ok('cancelar una cuota con pagos → 400', r.s === 400, msg(r))
r = await req(admin, 'PATCH', `/pagos/${parcial.id}/anular`, {}); ok('anular sin motivo → 400', r.s === 400, msg(r))
r = await req(admin, 'PATCH', `/pagos/${parcial.id}/anular`, { motivo: 'Cargado por error' }); ok('anular un pago', r.d.estado === 'Anulado', msg(r))
ok('anular devuelve la deuda', (await saldo()).saldo === 4000)
r = await req(admin, 'GET', '/pagos'); ok('el anulado no suma', r.d.totalCobrado === 6000, msg(r))
r = await req(admin, 'PATCH', `/membresias/${renovacion.id}/cancelar`); ok('cancelar una cuota sin pagos', r.s === 200 && r.d.situacion === 'Cancelada' && r.d.saldo === 0, msg(r))
r = await pagar(100, false, renovacion.id); ok('no se paga una cuota cancelada', r.s === 400, msg(r))

// ---------- Cada socio ve solo lo suyo ----------
r = await req(anaTok, 'GET', '/mi/perfil'); ok('Ana ve su perfil', r.d.id === anaId, msg(r))
r = await req(anaTok, 'GET', '/mi/membresias'); ok('Ana ve solo sus cuotas', r.d.length === 2 && r.d.every((m) => m.socioId === anaId), msg(r))
r = await req(juan, 'GET', '/mi/pagos'); ok('Juan no ve los pagos de Ana', r.s === 200 && !JSON.stringify(r.d).includes('Gómez'), msg(r))
r = await req(juan, 'PUT', '/mi/perfil', { telefono: '11 9999', dni: '1', contactoEmergencia: { nombre: 'María', telefono: '1', vinculo: 'Hermana' } })
ok('el socio edita su teléfono pero no su DNI', r.s === 200 && r.d.telefono === '11 9999' && r.d.dni === '30111222', msg(r))

// ---------- Estado e historial ----------
r = await req(admin, 'PATCH', `/socios/${anaId}/estado`, { estado: 'Suspendido', motivo: 'Prueba' }); ok('suspender', r.s === 200 && r.d.estado === 'Suspendido', msg(r))
r = await req(admin, 'GET', `/historial?socioId=${anaId}&tamanioPagina=100`)
for (const [entidad, accion] of [['Socio', 'Alta'], ['Socio', 'CambioEstado'], ['Membresia', 'Alta'], ['Membresia', 'Cancelacion'], ['Pago', 'Confirmacion'], ['Pago', 'Anulacion']])
  ok(`historial: ${entidad} ${accion}`, r.d.items.some((h) => h.entidad === entidad && h.accion === accion), msg(r))

// ---------- Emails y contraseñas ----------
const a = await req(null, 'POST', '/auth/olvide-password', { email: 'ana@example.com' })
const b = await req(null, 'POST', '/auth/olvide-password', { email: 'nadie@example.com' })
ok('olvidé mi contraseña no revela si el email existe', a.s === b.s && a.s < 300 && JSON.stringify(a.d) === JSON.stringify(b.d), msg(a) + msg(b))
r = await req(null, 'POST', '/auth/restablecer-password', { email: 'ana@example.com', token: 'xx', passwordNueva: 'nueva12345' }); ok('restablecer con un link falso → 400', r.s === 400, msg(r))
r = await req(null, 'POST', '/auth/confirmar-email', { usuarioId: '00000000-0000-0000-0000-000000000000', token: 'xx' }); ok('confirmar email con un link falso → 400', r.s === 400, msg(r))
ok('la contraseña de Ana no cambió', !!(await login('ana@example.com', 'anagomez1')))

fin()
