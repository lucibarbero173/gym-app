const BASE_URL = (import.meta.env.VITE_API_URL ?? '').replace(/\/$/, '') + '/api'
const CLAVE_SESION = 'gymapp.sesion'

/** Error de la API con el mensaje listo para mostrar al usuario. */
export class ApiError extends Error {
  status: number
  errores?: Record<string, string[]>
  constructor(status: number, mensaje: string, errores?: Record<string, string[]>) {
    super(mensaje)
    this.status = status
    this.errores = errores
  }
}

let alExpirarSesion: (() => void) | null = null
/** Lo registra AuthContext para cerrar la sesión si la API responde 401. */
export function onSesionExpirada(fn: () => void) {
  alExpirarSesion = fn
}

export function leerToken(): string | null {
  try {
    const raw = localStorage.getItem(CLAVE_SESION)
    return raw ? (JSON.parse(raw).token as string) : null
  } catch {
    return null
  }
}

export const claveSesion = CLAVE_SESION

type Metodo = 'GET' | 'POST' | 'PUT' | 'PATCH' | 'DELETE'

/** Token de un lector de acceso (kiosco). Si se pasa, se usa en lugar de la sesión del usuario. */
interface Opciones {
  dispositivo?: string
  /** Devolver el cuerpo como Blob (archivos privados) en lugar de JSON. */
  blob?: boolean
}

async function request<T>(metodo: Metodo, ruta: string, body?: unknown, opciones: Opciones = {}): Promise<T> {
  const headers: Record<string, string> = { Accept: opciones.blob ? '*/*' : 'application/json' }
  const esFormulario = body instanceof FormData
  // Con FormData el navegador arma el Content-Type (multipart con su boundary).
  if (body !== undefined && !esFormulario) headers['Content-Type'] = 'application/json'
  const token = opciones.dispositivo ? null : leerToken()
  if (token) headers.Authorization = `Bearer ${token}`
  if (opciones.dispositivo) headers['X-Dispositivo-Token'] = opciones.dispositivo

  let resp: Response
  try {
    resp = await fetch(BASE_URL + ruta, {
      method: metodo,
      headers,
      body: body === undefined ? undefined : esFormulario ? body : JSON.stringify(body),
    })
  } catch {
    throw new ApiError(0, 'No se pudo conectar con el servidor. Revisá tu conexión.')
  }

  if (resp.status === 401 && opciones.dispositivo) {
    throw new ApiError(401, 'Este lector no está vinculado o fue desactivado.')
  }
  if (resp.status === 401 && token) {
    alExpirarSesion?.()
    throw new ApiError(401, 'Tu sesión venció. Volvé a ingresar.')
  }

  if (!resp.ok) throw await aError(resp)
  if (resp.status === 204) return undefined as T
  if (opciones.blob) return (await resp.blob()) as T
  return (await resp.json()) as T
}

async function aError(resp: Response): Promise<ApiError> {
  let data: { title?: string; errors?: Record<string, string[]> } | null = null
  try {
    data = await resp.json()
  } catch {
    /* sin cuerpo */
  }

  if (data?.errors) {
    // Errores de validación: se muestran los mensajes de cada campo.
    const mensajes = Object.values(data.errors).flat()
    return new ApiError(resp.status, mensajes.join(' ') || 'Revisá los datos ingresados.', data.errors)
  }

  const porDefecto: Record<number, string> = {
    400: 'Revisá los datos ingresados.',
    403: 'No tenés permiso para hacer esto.',
    404: 'No se encontró lo que buscabas.',
    429: 'Demasiados intentos. Esperá un minuto y probá de nuevo.',
    500: 'Ocurrió un error en el servidor.',
  }
  const titulo = data?.title && !/^(Forbidden|Not Found|Unauthorized|Too Many Requests)$/.test(data.title) ? data.title : undefined
  return new ApiError(resp.status, titulo ?? porDefecto[resp.status] ?? 'Ocurrió un error.')
}

/** URL base del servidor (sin /api), para SignalR. */
export const SERVIDOR = BASE_URL.replace(/\/api$/, '')

/** Llamadas de un lector de acceso, autenticado con su token de dispositivo. */
export const apiDispositivo = (token: string) => ({
  get: <T>(ruta: string) => request<T>('GET', ruta, undefined, { dispositivo: token }),
  post: <T>(ruta: string, body?: unknown) => request<T>('POST', ruta, body ?? {}, { dispositivo: token }),
})

export const api = {
  get: <T>(ruta: string) => request<T>('GET', ruta),
  post: <T>(ruta: string, body?: unknown) => request<T>('POST', ruta, body ?? {}),
  put: <T>(ruta: string, body: unknown) => request<T>('PUT', ruta, body),
  patch: <T>(ruta: string, body?: unknown) => request<T>('PATCH', ruta, body ?? {}),
  del: <T = void>(ruta: string) => request<T>('DELETE', ruta),
  /** Sube un formulario multipart (archivos). */
  subir: <T>(ruta: string, formulario: FormData) => request<T>('POST', ruta, formulario),
  /** Descarga un archivo privado con la sesión del usuario (las etiquetas <img> no pueden mandar el token). */
  blob: (ruta: string) => request<Blob>('GET', ruta, undefined, { blob: true }),
}

/** Arma un query string ignorando valores vacíos. */
export function qs(params: Record<string, string | number | boolean | null | undefined>): string {
  const p = new URLSearchParams()
  for (const [k, v] of Object.entries(params)) {
    if (v !== undefined && v !== null && v !== '') p.set(k, String(v))
  }
  const s = p.toString()
  return s ? `?${s}` : ''
}
