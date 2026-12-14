import { useState } from 'react'
import { miApi } from '../../api/mi'
import { useAuth } from '../../auth/useAuth'
import { Alerta } from '../../components/ui'
import { mensajeError } from '../../utils/useCarga'

/** Aviso para que el socio confirme su email (si todavía no lo hizo). */
export function AvisoEmail() {
  const { usuario } = useAuth()
  const [mensaje, setMensaje] = useState<{ tipo: 'ok' | 'error'; texto: string } | null>(null)
  const [enviando, setEnviando] = useState(false)

  if (!usuario || usuario.emailConfirmado) return null

  async function reenviar() {
    setEnviando(true)
    try {
      await miApi.reenviarConfirmacion()
      setMensaje({ tipo: 'ok', texto: `Te mandamos el link a ${usuario!.email}. Revisá también la carpeta de spam.` })
    } catch (e) {
      setMensaje({ tipo: 'error', texto: mensajeError(e) })
    } finally {
      setEnviando(false)
    }
  }

  if (mensaje) return <Alerta tipo={mensaje.tipo}>{mensaje.texto}</Alerta>
  return (
    <Alerta tipo="aviso">
      Confirmá tu email para recibir avisos de tu cuota y novedades del gimnasio.{' '}
      <button className="btn-link" onClick={reenviar} disabled={enviando}>
        {enviando ? 'Enviando…' : 'Reenviar link'}
      </button>
    </Alerta>
  )
}
