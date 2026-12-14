import { HubConnectionBuilder, HubConnectionState, LogLevel } from '@microsoft/signalr'
import { useEffect, useRef, useState } from 'react'
import { accesoApi } from '../api/acceso'
import { leerToken, SERVIDOR } from '../api/client'
import type { Ocupacion, ResultadoAcceso } from '../api/tipos'

/**
 * Ocupación del gimnasio en tiempo real (SignalR). Si se pasa `alAcceso`, también recibe cada
 * entrada/salida/rechazo (solo llega a los administradores).
 */
export function useOcupacion(alAcceso?: (r: ResultadoAcceso) => void) {
  const [ocupacion, setOcupacion] = useState<Ocupacion | null>(null)
  const [conectado, setConectado] = useState(false)
  const callback = useRef(alAcceso)
  useEffect(() => {
    callback.current = alAcceso
  })

  useEffect(() => {
    let activo = true
    accesoApi.ocupacion().then((o) => activo && setOcupacion(o)).catch(() => {})

    const conexion = new HubConnectionBuilder()
      .withUrl(`${SERVIDOR}/hubs/ocupacion`, { accessTokenFactory: () => leerToken() ?? '' })
      .withAutomaticReconnect()
      .configureLogging(LogLevel.Warning)
      .build()

    // Los handlers no devuelven nada: SignalR toma un valor devuelto como respuesta al servidor.
    conexion.on('ocupacion', (o: Ocupacion) => {
      setOcupacion(o)
    })
    conexion.on('acceso', (r: ResultadoAcceso) => {
      callback.current?.(r)
    })
    conexion.onreconnected(() => {
      setConectado(true)
      accesoApi.ocupacion().then(setOcupacion).catch(() => {})
    })
    conexion.onreconnecting(() => setConectado(false))
    conexion.onclose(() => setConectado(false))

    conexion
      .start()
      .then(() => activo && setConectado(true))
      .catch(() => activo && setConectado(false))

    return () => {
      activo = false
      if (conexion.state !== HubConnectionState.Disconnected) conexion.stop()
    }
  }, [])

  return { ocupacion, conectado }
}

/** Nivel de ocupación para mostrar al socio. */
export function nivelOcupacion(o: Ocupacion): { texto: string; tono: 'ok' | 'aviso' | 'error' } {
  const pct = o.capacidad > 0 ? o.adentro / o.capacidad : 0
  if (pct < 0.4) return { texto: 'Tranquilo', tono: 'ok' }
  if (pct < 0.75) return { texto: 'Moderado', tono: 'aviso' }
  return { texto: 'Lleno', tono: 'error' }
}
