import { useState, type FormEvent } from 'react'
import { Link, useSearchParams } from 'react-router'
import { authApi } from '../api/auth'
import { Alerta, Campo } from '../components/ui'
import { AuthLayout } from '../components/AuthLayout'
import { mensajeError } from '../utils/useCarga'

export function RestablecerPassword() {
  const [params] = useSearchParams()
  const email = params.get('email') ?? ''
  const token = params.get('token') ?? ''
  const [password, setPassword] = useState('')
  const [repetir, setRepetir] = useState('')
  const [listo, setListo] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [enviando, setEnviando] = useState(false)

  async function enviar(e: FormEvent) {
    e.preventDefault()
    if (password !== repetir) return setError('Las contraseñas no coinciden.')
    setError(null)
    setEnviando(true)
    try {
      await authApi.restablecerPassword(email, token, password)
      setListo(true)
    } catch (err) {
      setError(mensajeError(err))
    } finally {
      setEnviando(false)
    }
  }

  return (
    <AuthLayout imagen="alt" titulo={<>Nueva <span className="acento">contraseña</span></>}>
      <form className="form-auth" onSubmit={enviar}>
        {!email || !token ? (
          <Alerta>El link no es válido. Pedí uno nuevo desde "Olvidé mi contraseña".</Alerta>
        ) : listo ? (
          <Alerta tipo="ok">¡Listo! Ya podés ingresar con tu nueva contraseña.</Alerta>
        ) : (
          <>
            <p className="subtitulo">{email}</p>
            <Alerta>{error}</Alerta>
            <Campo label="Contraseña nueva" ayuda="Mínimo 8 caracteres, con al menos una minúscula y un número.">
              <input type="password" autoComplete="new-password" required value={password} onChange={(e) => setPassword(e.target.value)} />
            </Campo>
            <Campo label="Repetí la contraseña">
              <input type="password" autoComplete="new-password" required value={repetir} onChange={(e) => setRepetir(e.target.value)} />
            </Campo>
            <button className="btn btn-primario btn-bloque" disabled={enviando}>
              {enviando ? 'Guardando…' : 'Guardar contraseña'}
            </button>
          </>
        )}
        <Link to="/login" className="link-secundario">
          Ir al ingreso
        </Link>
      </form>
    </AuthLayout>
  )
}
