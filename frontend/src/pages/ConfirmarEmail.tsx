import { useEffect, useRef, useState } from 'react'
import { Link, useSearchParams } from 'react-router'
import { authApi } from '../api/auth'
import { useAuth } from '../auth/useAuth'
import { Alerta, Cargando } from '../components/ui'
import { AuthLayout } from '../components/AuthLayout'
import { mensajeError } from '../utils/useCarga'

export function ConfirmarEmail() {
  const [params] = useSearchParams()
  const { usuario, refrescar } = useAuth()
  const usuarioId = params.get('usuarioId')
  const token = params.get('token')
  const linkValido = !!usuarioId && !!token
  const [estado, setEstado] = useState<'cargando' | 'ok' | 'error'>(linkValido ? 'cargando' : 'error')
  const [error, setError] = useState<string | null>(linkValido ? null : 'El link no es válido.')
  const enviado = useRef(false)

  useEffect(() => {
    // Evita el doble envío del StrictMode en desarrollo.
    if (enviado.current || !usuarioId || !token) return
    enviado.current = true

    authApi
      .confirmarEmail(usuarioId, token)
      .then(() => {
        setEstado('ok')
        if (usuario) refrescar().catch(() => {})
      })
      .catch((e) => {
        setEstado('error')
        setError(mensajeError(e))
      })
  }, [usuarioId, token, usuario, refrescar])

  return (
    <AuthLayout imagen="alt" titulo={<>Confirmar <span className="acento">email</span></>}>
      <div className="form-auth">
        {estado === 'cargando' && <Cargando texto="Confirmando…" />}
        {estado === 'ok' && <Alerta tipo="ok">¡Tu email quedó confirmado! Ya vas a recibir los avisos del gimnasio.</Alerta>}
        {estado === 'error' && <Alerta>{error}</Alerta>}
        <Link to={usuario ? '/' : '/login'} className="link-secundario">
          {usuario ? 'Ir a la app' : 'Ir al ingreso'}
        </Link>
      </div>
    </AuthLayout>
  )
}
