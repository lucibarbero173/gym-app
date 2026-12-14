import type { ReactNode } from 'react'
import { Logo } from './Logo'

/**
 * Pantallas de acceso: formulario a la izquierda e imagen a la derecha (en el celular, solo el formulario).
 * Imágenes en /public/img: login.jpg (ingreso) y auth-alt.jpg (pantallas secundarias, teñida de rojo).
 * Si faltan, queda un fondo abstracto en rojo y negro.
 */
const ANIO = new Date().getFullYear()

export function AuthLayout({
  titulo,
  subtitulo,
  children,
  imagen = 'login',
}: {
  titulo: ReactNode
  subtitulo?: ReactNode
  children: ReactNode
  imagen?: 'login' | 'alt'
}) {
  return (
    <div className={`auth auth-${imagen}`}>
      <div className="auth-panel">
        <div className="auth-contenido">
          <Logo grande />
          <h1 className="auth-titulo">{titulo}</h1>
          {subtitulo && <p className="auth-subtitulo">{subtitulo}</p>}
          {children}
        </div>
        <p className="auth-pie">© {ANIO} Lua.Dev_ Fitness</p>
      </div>
      <div className="auth-imagen" aria-hidden>
        <div className="auth-imagen-marco" />
      </div>
    </div>
  )
}
