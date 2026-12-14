import { Menu, X, type LucideIcon } from 'lucide-react'
import { Suspense, useState, type ReactNode } from 'react'
import { NavLink, Outlet } from 'react-router'
import { Campanita } from './Campanita'
import { Logo } from './Logo'
import { UserMenu, type ItemMenu } from './UserMenu'
import { Cargando } from './ui'

export interface ItemNav {
  to: string
  texto: string
  icono: LucideIcon
  end?: boolean
  /** Botón central resaltado en la navegación inferior (por ejemplo, el QR). */
  destacado?: boolean
}

/**
 * Estructura común de las tres vistas: barra lateral (en el celular se abre con ☰),
 * barra superior con el menú del usuario y, opcionalmente, navegación inferior para el celular.
 */
const ANIO = new Date().getFullYear()

export function Shell({
  items,
  rutaPerfil,
  navInferior = false,
  pie,
  menuExtra,
}: {
  items: ItemNav[]
  rutaPerfil: string
  navInferior?: boolean
  pie?: ReactNode
  /** Accesos extra en el menú del usuario. */
  menuExtra?: ItemMenu[]
}) {
  const [abierto, setAbierto] = useState(false)

  return (
    <div className={`shell ${navInferior ? 'con-nav-inferior' : ''}`}>
      <aside className={`lateral ${abierto ? 'abierto' : ''}`}>
        <div className="lateral-logo">
          <Logo />
          <button className="btn-icono solo-movil" onClick={() => setAbierto(false)} aria-label="Cerrar menú">
            <X size={20} />
          </button>
        </div>
        <nav className="lateral-nav" onClick={() => setAbierto(false)}>
          {items.map(({ to, texto, icono: Icono, end }) => (
            <NavLink key={to} to={to} end={end}>
              <Icono size={18} />
              {texto}
            </NavLink>
          ))}
        </nav>
        <div className="lateral-imagen" aria-hidden>
          {pie}
        </div>
      </aside>
      {abierto && <div className="lateral-fondo" onClick={() => setAbierto(false)} />}

      <div className="shell-principal">
        <header className="barra-superior">
          <button
            className={`btn-icono ${navInferior ? 'oculto' : 'solo-movil'}`}
            onClick={() => setAbierto(true)}
            aria-label="Abrir menú"
          >
            <Menu size={22} />
          </button>
          <span className="solo-movil barra-logo">
            <Logo />
          </span>
          <div className="barra-derecha">
            <Campanita rutaTodas={`/${rutaPerfil.split('/')[1]}/notificaciones`} />
            <UserMenu rutaPerfil={rutaPerfil} extras={menuExtra} />
          </div>
        </header>
        <main className="contenido">
          <Suspense fallback={<Cargando />}>
            <Outlet />
          </Suspense>
        </main>
        <footer className="pie">© {ANIO} Lua.Dev_ Fitness</footer>
      </div>

      {navInferior && (
        <nav className="nav-inferior">
          {items.map(({ to, texto, icono: Icono, end, destacado }) => (
            <NavLink key={to} to={to} end={end} className={destacado ? 'nav-destacado' : undefined}>
              <span className="nav-icono">
                <Icono size={destacado ? 26 : 22} />
              </span>
              {texto}
            </NavLink>
          ))}
        </nav>
      )}
    </div>
  )
}
