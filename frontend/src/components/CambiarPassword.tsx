import { useEffect, useState, type FormEvent } from 'react'
import { useLocation } from 'react-router'
import { authApi } from '../api/auth'
import { mensajeError } from '../utils/useCarga'
import { Alerta, Campo, Tarjeta } from './ui'

export function CambiarPassword() {
  const { hash } = useLocation()
  // Desde el menú del usuario se llega con #password: se baja hasta esta tarjeta.
  useEffect(() => {
    if (hash === '#password') document.getElementById('password')?.scrollIntoView({ behavior: 'smooth' })
  }, [hash])
  const [actual, setActual] = useState('')
  const [nueva, setNueva] = useState('')
  const [repetir, setRepetir] = useState('')
  const [mensaje, setMensaje] = useState<{ tipo: 'ok' | 'error'; texto: string } | null>(null)
  const [guardando, setGuardando] = useState(false)

  async function guardar(e: FormEvent) {
    e.preventDefault()
    if (nueva !== repetir) return setMensaje({ tipo: 'error', texto: 'Las contraseñas nuevas no coinciden.' })
    setGuardando(true)
    setMensaje(null)
    try {
      await authApi.cambiarPassword(actual, nueva)
      setActual('')
      setNueva('')
      setRepetir('')
      setMensaje({ tipo: 'ok', texto: 'Contraseña actualizada.' })
    } catch (err) {
      setMensaje({ tipo: 'error', texto: mensajeError(err) })
    } finally {
      setGuardando(false)
    }
  }

  return (
    <Tarjeta titulo="Contraseña y seguridad" subtitulo="Cambiá tu contraseña de acceso" id="password">
      <form onSubmit={guardar}>
        <Campo label="Contraseña actual">
          <input type="password" autoComplete="current-password" required value={actual} onChange={(e) => setActual(e.target.value)} />
        </Campo>
        <Campo label="Contraseña nueva" ayuda="Mínimo 8 caracteres, con una minúscula y un número.">
          <input type="password" autoComplete="new-password" required value={nueva} onChange={(e) => setNueva(e.target.value)} />
        </Campo>
        <Campo label="Repetí la contraseña nueva">
          <input type="password" autoComplete="new-password" required value={repetir} onChange={(e) => setRepetir(e.target.value)} />
        </Campo>
        {mensaje && <Alerta tipo={mensaje.tipo}>{mensaje.texto}</Alerta>}
        <button className="btn btn-primario btn-bloque" disabled={guardando}>
          {guardando ? 'Guardando…' : 'Cambiar contraseña'}
        </button>
      </form>
    </Tarjeta>
  )
}
