import { useState, type FormEvent } from 'react'
import { Link, Navigate, useLocation, useNavigate } from 'react-router'
import { rutaInicio, useAuth } from '../auth/useAuth'
import { AuthLayout } from '../components/AuthLayout'
import { Alerta, Campo } from '../components/ui'
import { mensajeError } from '../utils/useCarga'

export function Login() {
  const { usuario, login } = useAuth()
  const navigate = useNavigate()
  const location = useLocation()
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [enviando, setEnviando] = useState(false)

  if (usuario) return <Navigate to={rutaInicio(usuario.rol)} replace />

  async function enviar(e: FormEvent) {
    e.preventDefault()
    setError(null)
    setEnviando(true)
    try {
      const u = await login(email, password)
      const desde = (location.state as { desde?: string } | null)?.desde
      navigate(desde?.startsWith(rutaInicio(u.rol)) ? desde : rutaInicio(u.rol), { replace: true })
    } catch (err) {
      setError(mensajeError(err))
    } finally {
      setEnviando(false)
    }
  }

  return (
    <AuthLayout titulo={<>Bienvenido <span className="acento">de vuelta</span></>} subtitulo="Ingresá con tu email y contraseña">
      <form className="form-auth" onSubmit={enviar}>
        <Alerta>{error}</Alerta>
        <Campo label="Email">
          <input type="email" autoComplete="username" required value={email} onChange={(e) => setEmail(e.target.value)} />
        </Campo>
        <Campo label="Contraseña">
          <input
            type="password"
            autoComplete="current-password"
            required
            value={password}
            onChange={(e) => setPassword(e.target.value)}
          />
        </Campo>
        <button className="btn btn-primario btn-bloque" disabled={enviando}>
          {enviando ? 'Ingresando…' : 'Ingresar'}
        </button>
        <Link to="/olvide-password" className="link-secundario">
          Olvidé mi contraseña
        </Link>
      </form>
    </AuthLayout>
  )
}
