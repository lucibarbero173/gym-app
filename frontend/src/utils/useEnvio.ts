import { useState } from 'react'
import { mensajeError } from './useCarga'

/** Hook chico para el envío de formularios de los modales. */
export function useEnvio() {
  const [error, setError] = useState<string | null>(null)
  const [enviando, setEnviando] = useState(false)
  async function ejecutar(fn: () => Promise<void>) {
    setError(null)
    setEnviando(true)
    try {
      await fn()
    } catch (e) {
      setError(mensajeError(e))
    } finally {
      setEnviando(false)
    }
  }
  return { error, enviando, ejecutar }
}
