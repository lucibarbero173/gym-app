import { useCallback, useEffect, useRef, useState } from 'react'
import { ApiError } from '../api/client'

type Dep = string | number | boolean | null | undefined

interface Estado<T> {
  datos: T | null
  error: string | null
  /** Clave del pedido que produjo este estado: si no coincide con la actual, se está cargando. */
  clave: string | null
}

/**
 * Carga datos de la API con estados de carga y error.
 * Se vuelve a pedir cuando cambia algún valor de `deps` o al llamar a `recargar`.
 */
export function useCarga<T>(fn: () => Promise<T>, deps: Dep[]) {
  const fnRef = useRef(fn)
  useEffect(() => {
    fnRef.current = fn
  })

  const [version, setVersion] = useState(0)
  const [estado, setEstado] = useState<Estado<T>>({ datos: null, error: null, clave: null })
  const clave = JSON.stringify([...deps, version])

  useEffect(() => {
    let vigente = true
    fnRef
      .current()
      .then((datos) => vigente && setEstado({ datos, error: null, clave }))
      .catch((e) => vigente && setEstado((s) => ({ datos: s.datos, error: mensajeError(e), clave })))
    return () => {
      vigente = false
    }
  }, [clave])

  const recargar = useCallback(() => setVersion((v) => v + 1), [])
  const setDatos = useCallback((datos: T) => setEstado((s) => ({ ...s, datos })), [])

  return { datos: estado.datos, error: estado.error, cargando: estado.clave !== clave, recargar, setDatos }
}

export function mensajeError(e: unknown): string {
  if (e instanceof ApiError) return e.message
  return 'Ocurrió un error inesperado.'
}
