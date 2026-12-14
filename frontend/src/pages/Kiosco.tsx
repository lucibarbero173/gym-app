import { Camera, CameraOff, CheckCircle2, Delete, Hash, LogOut, ScanLine, Users, XCircle } from 'lucide-react'
import { useCallback, useEffect, useMemo, useRef, useState } from 'react'
import { useSearchParams } from 'react-router'
import { kioscoApi } from '../api/acceso'
import { ApiError } from '../api/client'
import type { Ocupacion, ResultadoAcceso } from '../api/tipos'
import { Logo } from '../components/Logo'

const CLAVE_TOKEN = 'gymapp.dispositivo'
/** Cuánto queda el resultado en pantalla antes de volver a la espera. */
const MS_RESULTADO = 4000
const MS_RESULTADO_RECHAZO = 7000
/** Un lector USB "tipea" todo el código en pocos ms; si pasa más tiempo entre teclas, se descarta lo anterior. */
const MS_ENTRE_TECLAS = 80

type Estado = 'verificando' | 'sin-vincular' | 'listo'
type Resultado = ResultadoAcceso | { error: string }

/** Pitido corto para que el socio sepa que se leyó el código sin mirar la pantalla. */
function pitar(ok: boolean) {
  try {
    const ctx = new AudioContext()
    const osc = ctx.createOscillator()
    const gan = ctx.createGain()
    osc.frequency.value = ok ? 880 : 220
    osc.type = ok ? 'sine' : 'square'
    gan.gain.setValueAtTime(0.15, ctx.currentTime)
    gan.gain.exponentialRampToValueAtTime(0.001, ctx.currentTime + (ok ? 0.18 : 0.45))
    osc.connect(gan).connect(ctx.destination)
    osc.start()
    osc.stop(ctx.currentTime + 0.5)
    osc.onended = () => ctx.close()
  } catch {
    /* sin audio */
  }
}

/**
 * Pantalla del lector de la entrada. No usa sesión de usuario: se autentica con el token del
 * dispositivo, que se guarda al abrir el link de vinculación (/kiosco?vincular=...).
 */
export function Kiosco() {
  const [params, setParams] = useSearchParams()
  // El token llega una sola vez en el link de vinculación; después se lee de localStorage.
  const [token] = useState(() => params.get('vincular') ?? localStorage.getItem(CLAVE_TOKEN))
  const [estado, setEstado] = useState<Estado>(token ? 'verificando' : 'sin-vincular')
  const [nombre, setNombre] = useState('')
  const [intento, setIntento] = useState(0)

  // Vinculación: se guarda el token y se saca de la barra de direcciones.
  useEffect(() => {
    const nuevo = params.get('vincular')
    if (!nuevo) return
    localStorage.setItem(CLAVE_TOKEN, nuevo)
    setParams({}, { replace: true })
  }, [params, setParams])

  useEffect(() => {
    if (!token) return
    let vigente = true
    kioscoApi(token)
      .yo()
      .then((d) => {
        if (!vigente) return
        setNombre(d.nombre)
        setEstado('listo')
      })
      .catch((e) => {
        if (!vigente) return
        if (e instanceof ApiError && e.status === 401) {
          localStorage.removeItem(CLAVE_TOKEN)
          setEstado('sin-vincular')
        } else setTimeout(() => vigente && setIntento((i) => i + 1), 5000) // sin conexión: reintenta
      })
    return () => {
      vigente = false
    }
  }, [token, intento])

  return (
    <div className="kiosco">
      {estado === 'verificando' && <p className="kiosco-mensaje">Conectando…</p>}
      {estado === 'sin-vincular' && (
        <div className="kiosco-mensaje">
          <Logo />
          <h1>Este dispositivo no está vinculado</h1>
          <p>Pedile al administrador que lo vincule desde Asistencias → Dispositivos y abrí acá el link que se genera.</p>
        </div>
      )}
      {estado === 'listo' && token && <PantallaKiosco token={token} nombre={nombre} />}
    </div>
  )
}

function PantallaKiosco({ token, nombre }: { token: string; nombre: string }) {
  const api = useMemo(() => kioscoApi(token), [token])
  const [resultado, setResultado] = useState<Resultado | null>(null)
  const [ocupacion, setOcupacion] = useState<Ocupacion | null>(null)
  const [modoDni, setModoDni] = useState(false)
  const [camara, setCamara] = useState(false)
  const ocupado = useRef(false)

  // La ocupación se consulta cada 30 s y se actualiza con cada resultado.
  useEffect(() => {
    const pedir = () => api.ocupacion().then(setOcupacion).catch(() => {})
    pedir()
    const i = setInterval(pedir, 30000)
    return () => clearInterval(i)
  }, [api])

  const procesar = useCallback(
    async (fn: () => Promise<ResultadoAcceso>) => {
      if (ocupado.current) return
      ocupado.current = true
      try {
        const r = await fn()
        setResultado(r)
        setOcupacion((o) => (o ? { ...o, adentro: r.adentro } : o))
        pitar(r.permitido)
      } catch (e) {
        setResultado({ error: e instanceof ApiError ? e.message : 'No se pudo conectar con el servidor.' })
        pitar(false)
      }
    },
    [],
  )

  const leerQr = useCallback((codigo: string) => procesar(() => api.qr(codigo.trim())), [api, procesar])

  // Vuelve a la pantalla de espera después de unos segundos.
  useEffect(() => {
    if (!resultado) return
    const rechazado = 'error' in resultado || !resultado.permitido
    const t = setTimeout(() => {
      setResultado(null)
      ocupado.current = false
    }, rechazado ? MS_RESULTADO_RECHAZO : MS_RESULTADO)
    return () => clearTimeout(t)
  }, [resultado])

  // Lector USB (HID): llega como tipeo muy rápido que termina en Enter.
  useEffect(() => {
    if (modoDni) return
    let buffer = ''
    let ultima = 0
    function tecla(e: KeyboardEvent) {
      const ahora = performance.now()
      if (ahora - ultima > MS_ENTRE_TECLAS) buffer = ''
      ultima = ahora
      if (e.key === 'Enter') {
        if (buffer.length >= 20) leerQr(buffer)
        buffer = ''
      } else if (e.key.length === 1) buffer += e.key
    }
    window.addEventListener('keydown', tecla)
    return () => window.removeEventListener('keydown', tecla)
  }, [modoDni, leerQr])

  function cerrar() {
    setResultado(null)
    ocupado.current = false
  }

  return (
    <>
      <header className="kiosco-cabecera">
        <Logo />
        <div className="kiosco-ocupacion">
          <Users size={20} />
          <span>
            <strong>{ocupacion?.adentro ?? '—'}</strong> adentro
          </span>
        </div>
      </header>

      <main className="kiosco-cuerpo">
        {modoDni ? (
          <TecladoDni
            onEnviar={(dni) => {
              setModoDni(false)
              procesar(() => api.dni(dni))
            }}
            onCancelar={() => setModoDni(false)}
          />
        ) : (
          <>
            <Reloj />
            {camara ? (
              <EscanerCamara onLeer={leerQr} pausado={!!resultado} />
            ) : (
              <div className="kiosco-espera">
                <span className="kiosco-icono-qr">
                  <ScanLine size={72} strokeWidth={1.5} />
                </span>
                <h1>Acercá tu QR al lector</h1>
                <p>Abrí la app y tocá “Mi QR”</p>
              </div>
            )}
            <div className="kiosco-botones">
              <button className="btn kiosco-btn" onClick={() => setModoDni(true)}>
                <Hash size={22} /> Ingresar con DNI
              </button>
              <button className="btn kiosco-btn" onClick={() => setCamara((c) => !c)}>
                {camara ? <CameraOff size={22} /> : <Camera size={22} />} {camara ? 'Apagar cámara' : 'Usar cámara'}
              </button>
            </div>
          </>
        )}
      </main>
      <footer className="kiosco-pie">{nombre}</footer>

      {resultado && <PantallaResultado resultado={resultado} onCerrar={cerrar} />}
    </>
  )
}

function PantallaResultado({ resultado, onCerrar }: { resultado: Resultado; onCerrar: () => void }) {
  if ('error' in resultado)
    return (
      <div className="kiosco-resultado rechazo" role="alert" onClick={onCerrar}>
        <XCircle size={96} />
        <h1>No se pudo registrar</h1>
        <p className="kiosco-motivo">{resultado.error}</p>
      </div>
    )

  const { tipo, socioNombre, motivos, avisos } = resultado
  const clase = tipo === 'Entrada' ? 'entrada' : tipo === 'Salida' ? 'salida' : 'rechazo'
  return (
    <div className={`kiosco-resultado ${clase}`} role={tipo === 'Rechazado' ? 'alert' : 'status'} onClick={onCerrar}>
      {tipo === 'Entrada' && <CheckCircle2 size={96} />}
      {tipo === 'Salida' && <LogOut size={96} />}
      {tipo === 'Rechazado' && <XCircle size={96} />}
      <h1>{tipo === 'Entrada' ? `¡Bienvenido/a${socioNombre ? `, ${socioNombre.split(' ')[0]}` : ''}!` : tipo === 'Salida' ? `¡Hasta luego${socioNombre ? `, ${socioNombre.split(' ')[0]}` : ''}!` : 'Acceso denegado'}</h1>
      {tipo === 'Rechazado' && socioNombre && <p className="kiosco-nombre">{socioNombre}</p>}
      {motivos.map((m) => (
        <p key={m} className="kiosco-motivo">
          {m}
        </p>
      ))}
      {tipo === 'Rechazado' && <p className="kiosco-ayuda">Acercate a recepción.</p>}
      {avisos.length > 0 && (
        <ul className="kiosco-avisos">
          {avisos.map((a) => (
            <li key={a}>{a}</li>
          ))}
        </ul>
      )}
    </div>
  )
}

function Reloj() {
  const [ahora, setAhora] = useState(() => new Date())
  useEffect(() => {
    const i = setInterval(() => setAhora(new Date()), 1000)
    return () => clearInterval(i)
  }, [])
  return (
    <div className="kiosco-reloj">
      <span>{ahora.toLocaleTimeString('es-AR', { hour: '2-digit', minute: '2-digit' })}</span>
      <small>{ahora.toLocaleDateString('es-AR', { weekday: 'long', day: 'numeric', month: 'long' })}</small>
    </div>
  )
}

function TecladoDni({ onEnviar, onCancelar }: { onEnviar: (dni: string) => void; onCancelar: () => void }) {
  const [dni, setDni] = useState('')
  const valido = dni.length >= 7

  // También se puede tipear con un teclado físico.
  useEffect(() => {
    function tecla(e: KeyboardEvent) {
      if (/^\d$/.test(e.key)) setDni((d) => (d.length < 9 ? d + e.key : d))
      else if (e.key === 'Backspace') setDni((d) => d.slice(0, -1))
      else if (e.key === 'Escape') onCancelar()
      else if (e.key === 'Enter' && dni.length >= 7) onEnviar(dni)
    }
    window.addEventListener('keydown', tecla)
    return () => window.removeEventListener('keydown', tecla)
  }, [dni, onEnviar, onCancelar])

  // Se cancela solo si nadie lo usa durante 30 s.
  useEffect(() => {
    const t = setTimeout(onCancelar, 30000)
    return () => clearTimeout(t)
  }, [dni, onCancelar])

  return (
    <div className="kiosco-dni">
      <h1>Ingresá tu DNI</h1>
      <output className="kiosco-dni-valor" aria-live="polite">
        {dni ? Number(dni).toLocaleString('es-AR') : <span>Sin puntos</span>}
      </output>
      <div className="teclado">
        {['1', '2', '3', '4', '5', '6', '7', '8', '9'].map((n) => (
          <button key={n} className="btn" onClick={() => setDni((d) => (d.length < 9 ? d + n : d))}>
            {n}
          </button>
        ))}
        <button className="btn" onClick={() => setDni((d) => d.slice(0, -1))} aria-label="Borrar">
          <Delete size={26} />
        </button>
        <button className="btn" onClick={() => setDni((d) => (d.length < 9 ? d + '0' : d))}>
          0
        </button>
        <button className="btn btn-primario" disabled={!valido} onClick={() => onEnviar(dni)}>
          OK
        </button>
      </div>
      <button className="btn btn-texto" onClick={onCancelar}>
        Volver
      </button>
    </div>
  )
}

function EscanerCamara({ onLeer, pausado }: { onLeer: (codigo: string) => void; pausado: boolean }) {
  const video = useRef<HTMLVideoElement>(null)
  const [error, setError] = useState<string | null>(null)
  const onLeerRef = useRef(onLeer)
  const pausadoRef = useRef(pausado)
  useEffect(() => {
    onLeerRef.current = onLeer
    pausadoRef.current = pausado
  })

  useEffect(() => {
    let escaner: { stop: () => void; destroy: () => void } | null = null
    let cancelado = false
    // qr-scanner se carga solo si se usa la cámara.
    import('qr-scanner').then(async ({ default: QrScanner }) => {
      if (cancelado || !video.current) return
      const s = new QrScanner(
        video.current,
        (r) => {
          if (!pausadoRef.current) onLeerRef.current(r.data)
        },
        { preferredCamera: 'user', highlightScanRegion: true, maxScansPerSecond: 5, returnDetailedScanResult: true },
      )
      escaner = s
      try {
        await s.start()
      } catch {
        if (!cancelado) setError('No se pudo usar la cámara. Revisá los permisos del navegador.')
      }
    })
    return () => {
      cancelado = true
      escaner?.stop()
      escaner?.destroy()
    }
  }, [])

  return (
    <div className="kiosco-camara">
      {error ? <p className="kiosco-motivo">{error}</p> : <video ref={video} muted playsInline />}
      <p>Mostrá tu QR a la cámara</p>
    </div>
  )
}
