import { useState, type FormEvent } from 'react'
import { Link } from 'react-router'
import { authApi } from '../api/auth'
import { Alerta, Campo } from '../components/ui'
import { AuthLayout } from '../components/AuthLayout'
import { mensajeError } from '../utils/useCarga'

export function OlvidePassword() {
  const [email, setEmail] = useState('')
  const [enviado, setEnviado] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [enviando, setEnviando] = useState(false)

  async function enviar(e: FormEvent) {
    e.preventDefault()
    setError(null)
    setEnviando(true)
    try {
      await authApi.olvidePassword(email)
      setEnviado(true)
    } catch (err) {
      setError(mensajeError(err))
    } finally {
      setEnviando(false)
    }
  }

  return (
    <AuthLayout imagen="alt" titulo={<>Olvidé mi <span className="acento">contraseña</span></>}>
      <form className="form-auth" onSubmit={enviar}>
        {enviado ? (
          <Alerta tipo="ok">
            Si el email está registrado, te enviamos un link para elegir una contraseña nueva. Revisá tu casilla (y la
            carpeta de spam).
          </Alerta>
        ) : (
          <>
            <p className="subtitulo">Te vamos a mandar un link a tu email para elegir una contraseña nueva.</p>
            <Alerta>{error}</Alerta>
            <Campo label="Email">
              <input type="email" required value={email} onChange={(e) => setEmail(e.target.value)} />
            </Campo>
            <button className="btn btn-primario btn-bloque" disabled={enviando}>
              {enviando ? 'Enviando…' : 'Enviar link'}
            </button>
          </>
        )}
        <Link to="/login" className="link-secundario">
          Volver al ingreso
        </Link>
      </form>
    </AuthLayout>
  )
}
