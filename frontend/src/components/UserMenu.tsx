import { ChevronDown, KeyRound, LogOut, Moon, Sun, UserRound, type LucideIcon } from 'lucide-react'
import { useEffect, useRef, useState } from 'react'
import { Link } from 'react-router'
import { useAuth } from '../auth/useAuth'
import { useTema } from '../tema/useTema'

function iniciales(nombre: string, email: string): string {
  const base = nombre && nombre !== 'Administrador' && nombre !== 'Profesor' ? nombre : email
  const partes = base.replace(/@.*/, '').split(/[\s._-]+/).filter(Boolean)
  return ((partes[0]?.[0] ?? '') + (partes[1]?.[0] ?? '')).toUpperCase() || '?'
}

/** Menú desplegable del usuario: perfil, contraseña, tema y cerrar sesión. */
export interface ItemMenu {
  to: string
  texto: string
  icono: LucideIcon
}

export function UserMenu({ rutaPerfil, extras = [] }: { rutaPerfil: string; extras?: ItemMenu[] }) {
  const { usuario, logout } = useAuth()
  const { tema, alternar } = useTema()
  const [abierto, setAbierto] = useState(false)
  const ref = useRef<HTMLDivElement>(null)

  useEffect(() => {
    if (!abierto) return
    const cerrarAfuera = (e: MouseEvent) => {
      if (!ref.current?.contains(e.target as Node)) setAbierto(false)
    }
    const cerrarEsc = (e: KeyboardEvent) => e.key === 'Escape' && setAbierto(false)
    document.addEventListener('mousedown', cerrarAfuera)
    document.addEventListener('keydown', cerrarEsc)
    return () => {
      document.removeEventListener('mousedown', cerrarAfuera)
      document.removeEventListener('keydown', cerrarEsc)
    }
  }, [abierto])

  if (!usuario) return null
  const tieneNombre = usuario.rol !== 'Administrador' && usuario.nombre !== usuario.rol
  const nombre = tieneNombre ? usuario.nombre : usuario.email

  return (
    <div className="user-menu" ref={ref}>
      <button
        className="user-menu-boton"
        onClick={() => setAbierto((a) => !a)}
        aria-haspopup="menu"
        aria-expanded={abierto}
      >
        <span className="avatar">{iniciales(usuario.nombre, usuario.email)}</span>
        <span className="user-menu-texto">
          <span className="user-menu-nombre">{nombre}</span>
          <span className="user-menu-rol">{usuario.rol}</span>
        </span>
        <ChevronDown size={16} className={`chevron ${abierto ? 'girado' : ''}`} />
      </button>

      {abierto && (
        <div className="user-menu-panel" role="menu">
          <div className="user-menu-cabecera">
            <span className="avatar avatar-grande">{iniciales(usuario.nombre, usuario.email)}</span>
            <div>
              <div className="user-menu-nombre">{tieneNombre ? usuario.nombre : usuario.rol}</div>
              <div className="texto-suave">{usuario.email}</div>
            </div>
          </div>
          <Link to={rutaPerfil} role="menuitem" onClick={() => setAbierto(false)}>
            <UserRound size={18} /> Mi perfil
          </Link>
          {extras.map(({ to, texto, icono: Icono }) => (
            <Link key={to} to={to} role="menuitem" onClick={() => setAbierto(false)}>
              <Icono size={18} /> {texto}
            </Link>
          ))}
          <Link to={`${rutaPerfil}#password`} role="menuitem" onClick={() => setAbierto(false)}>
            <KeyRound size={18} /> Cambiar contraseña
          </Link>
          <button role="menuitemcheckbox" aria-checked={tema === 'oscuro'} onClick={alternar}>
            {tema === 'oscuro' ? <Moon size={18} /> : <Sun size={18} />}
            Modo oscuro
            <span className={`switch ${tema === 'oscuro' ? 'on' : ''}`} aria-hidden />
          </button>
          <hr />
          <button role="menuitem" className="peligro" onClick={logout}>
            <LogOut size={18} /> Cerrar sesión
          </button>
        </div>
      )}
    </div>
  )
}
