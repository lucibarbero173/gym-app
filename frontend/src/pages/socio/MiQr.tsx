import { CheckCircle2, Sun, XCircle } from 'lucide-react'
import QRCode from 'qrcode'
import { useCallback, useEffect, useRef, useState } from 'react'
import { miApi } from '../../api/mi'
import type { QrSocio } from '../../api/tipos'
import { Alerta, Cargando, PageHeader } from '../../components/ui'
import { mensajeError } from '../../utils/useCarga'

/**
 * QR dinámico para entrar: se pide uno nuevo a la mitad de su validez, así siempre se muestra uno vigente.
 * Cada código sirve una sola vez y vence en segundos (una captura de pantalla no sirve).
 */
export function MiQr() {
  const [qr, setQr] = useState<QrSocio | null>(null)
  const [error, setError] = useState<string | null>(null)
  const [restante, setRestante] = useState(0)
  const canvas = useRef<HTMLCanvasElement>(null)

  const pedir = useCallback(async () => {
    try {
      const nuevo = await miApi.qr()
      setQr(nuevo)
      setError(null)
    } catch (e) {
      setError(mensajeError(e))
    }
  }, [])

  // Al volver a la pestaña se pide uno nuevo: el que estaba puede haber vencido.
  useEffect(() => {
    const alVolver = () => document.visibilityState === 'visible' && pedir()
    document.addEventListener('visibilitychange', alVolver)
    return () => document.removeEventListener('visibilitychange', alVolver)
  }, [pedir])

  // Primer pedido enseguida; después, a la mitad de la validez de cada código.
  useEffect(() => {
    const renovarEn = qr ? Math.max(3000, (qr.validezSegundos * 1000) / 2) : 0
    const t = setTimeout(pedir, renovarEn)
    return () => clearTimeout(t)
  }, [qr, pedir])

  // Cuenta regresiva hasta la próxima renovación.
  useEffect(() => {
    if (!qr) return
    const renovacion = Date.now() + (qr.validezSegundos * 1000) / 2
    const tick = () => setRestante(Math.max(0, Math.ceil((renovacion - Date.now()) / 1000)))
    tick()
    const i = setInterval(tick, 250)
    return () => clearInterval(i)
  }, [qr])

  useEffect(() => {
    if (qr && canvas.current)
      QRCode.toCanvas(canvas.current, qr.token, { width: 260, margin: 2, errorCorrectionLevel: 'M', color: { dark: '#0f0606', light: '#ffffff' } })
  }, [qr])

  const estado = qr?.estado
  const total = qr ? qr.validezSegundos / 2 : 1

  return (
    <>
      <PageHeader titulo="Mi QR" subtitulo="Mostralo en el lector de la entrada" />
      <Alerta>{error}</Alerta>
      {!qr && !error && <Cargando texto="Generando tu código…" />}
      {qr && estado && (
        <div className="qr-pantalla">
          <div className={`qr-estado ${estado.permitido ? 'qr-estado-ok' : 'qr-estado-error'}`}>
            {estado.permitido ? <CheckCircle2 size={20} /> : <XCircle size={20} />}
            <span>{estado.permitido ? 'Acceso habilitado' : 'Acceso bloqueado'}</span>
          </div>

          <div className="qr-marco">
            <canvas ref={canvas} aria-label="Código QR de acceso" />
            <div className="qr-progreso" aria-hidden>
              <span style={{ width: `${(restante / total) * 100}%` }} />
            </div>
          </div>
          <p className="texto-suave qr-renueva">Se renueva en {restante} s</p>

          {estado.motivos.map((m) => (
            <Alerta key={m}>{m}</Alerta>
          ))}
          {estado.avisos.map((a) => (
            <Alerta key={a} tipo="aviso">
              {a}
            </Alerta>
          ))}
          <p className="qr-brillo texto-suave">
            <Sun size={16} /> Subí el brillo de la pantalla para que el lector lo lea más rápido.
          </p>
        </div>
      )}
    </>
  )
}
