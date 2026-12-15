// Ayudas compartidas por las pruebas. Las variables las pone correr.mjs: las contraseñas se inventan en cada corrida.
import { execFileSync } from 'node:child_process'

if (!process.env.PRUEBAS_API) {
  console.error('Estas pruebas no se corren sueltas: usá "node pruebas/correr.mjs".')
  process.exit(2)
}

export const API = process.env.PRUEBAS_API
export const CLAVE_ADMIN = process.env.PRUEBAS_CLAVE_ADMIN
export const CLAVE_DEV = process.env.PRUEBAS_CLAVE_DEV

let controles = 0
let fallas = 0

/** Un control. El detalle se muestra solo si falla. */
export function ok(nombre, cumple, detalle = '') {
  controles++
  if (!cumple) fallas++
  console.log(`${cumple ? 'OK   ' : 'FALLA'} ${nombre}${!cumple && detalle !== '' ? ` — ${detalle}` : ''}`)
}

/** Cierra el archivo de pruebas. Uno que no controló nada también es una falla. */
export function fin() {
  if (controles === 0) console.log('FALLA: el archivo no controló nada')
  console.log(`TOTAL ${controles} controles, ${fallas} fallas`)
  process.exitCode = fallas || controles === 0 ? 1 : 0
}

async function pedir(ruta, opciones) {
  const res = await fetch(API + ruta, opciones)
  const texto = await res.text()
  let d = texto
  try {
    d = JSON.parse(texto)
  } catch {
    /* no es JSON */
  }
  return { s: res.status, d, h: res.headers }
}

const autorizar = (token) => (token ? { Authorization: 'Bearer ' + token } : {})

/** Pedido a la API. Devuelve { s: status, d: datos, h: encabezados }. */
export function req(token, method, ruta, body) {
  if (body instanceof FormData) return pedir(ruta, { method, headers: autorizar(token), body })
  return pedir(ruta, {
    method,
    headers: { ...autorizar(token), ...(body ? { 'Content-Type': 'application/json' } : {}) },
    body: body ? JSON.stringify(body) : undefined,
  })
}

/** Pedido de un lector de acceso (kiosco), con su token de dispositivo. */
export const reqLector = (token, method, ruta, body) =>
  pedir(ruta, { method, headers: { 'X-Dispositivo-Token': token, 'Content-Type': 'application/json' }, body: body ? JSON.stringify(body) : undefined })

/** Sube un formulario con archivos. */
export function subir(token, ruta, campos) {
  const fd = new FormData()
  for (const [k, v] of Object.entries(campos)) fd.append(k, v)
  return req(token, 'POST', ruta, fd)
}

/** Baja un archivo privado. */
export async function bajar(token, ruta) {
  const res = await fetch(API + ruta, { headers: autorizar(token) })
  return {
    s: res.status,
    tipo: res.headers.get('content-type'),
    cache: res.headers.get('cache-control'),
    nosniff: res.headers.get('x-content-type-options'),
    bytes: Buffer.from(await res.arrayBuffer()),
  }
}

export const iniciarSesion = (email, password) => req(null, 'POST', '/auth/login', { email, password })
export const login = async (email, password) => (await iniciarSesion(email, password)).d.token

/** Resumen de una respuesta, para el detalle de una falla. */
export const msg = (r) => `${r.s} ${(typeof r.d === 'string' ? r.d : JSON.stringify(r.d))?.slice(0, 400)}`

/** Hoy en la zona del gimnasio (Argentina, UTC-3), yyyy-MM-dd. */
export const hoy = new Date(Date.now() - 3 * 3600e3).toISOString().slice(0, 10)
/** Hoy más n días. */
export const dia = (n) => new Date(Date.parse(hoy) + n * 864e5).toISOString().slice(0, 10)
/** "2026-12-18" → "18/12/2026" */
export const fechaAr = (iso) => iso.split('-').reverse().join('/')

export const FOTO = new URL('../frontend/public/img/sidebar.jpg', import.meta.url)

/**
 * SQL directo en la base de pruebas, solo para situaciones a las que no se llega por la API
 * (por ejemplo, que pase el tiempo). Null si no se encontró psql.
 */
export const sql = process.env.PRUEBAS_PSQL
  ? (consulta) => execFileSync(process.env.PRUEBAS_PSQL, ['-X', '-v', 'ON_ERROR_STOP=1', '-c', consulta], { stdio: 'pipe' })
  : null
