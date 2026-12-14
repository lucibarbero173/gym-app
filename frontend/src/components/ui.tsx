import { AlertTriangle, CheckCircle2, Info, X, type LucideIcon } from 'lucide-react'
import { useEffect, useRef, type ReactNode } from 'react'
import { Link } from 'react-router'

type Tono = 'ok' | 'aviso' | 'error' | 'neutro' | 'info'

export function Badge({ tono, children }: { tono: Tono; children: ReactNode }) {
  return (
    <span className={`badge badge-${tono}`}>
      {tono === 'error' ? <AlertTriangle size={12} aria-hidden /> : <span className="badge-punto" aria-hidden />}
      {children}
    </span>
  )
}

export function Alerta({ tipo = 'error', children }: { tipo?: 'error' | 'ok' | 'aviso' | 'info'; children: ReactNode }) {
  if (!children) return null
  return (
    <div className={`alerta alerta-${tipo}`} role={tipo === 'error' ? 'alert' : 'status'}>
      {tipo === 'ok' ? <CheckCircle2 size={18} /> : tipo === 'info' ? <Info size={18} /> : <AlertTriangle size={18} />}
      <div>{children}</div>
    </div>
  )
}

export function Cargando({ texto = 'Cargando…' }: { texto?: string }) {
  return <p className="cargando">{texto}</p>
}

export function Vacio({ children }: { children: ReactNode }) {
  return <p className="vacio">{children}</p>
}

export function Campo({ label, children, ayuda }: { label: string; children: ReactNode; ayuda?: string }) {
  return (
    <label className="campo">
      <span className="campo-label">{label}</span>
      {children}
      {ayuda && <span className="campo-ayuda">{ayuda}</span>}
    </label>
  )
}

export function Modal({ titulo, onCerrar, children }: { titulo: string; onCerrar: () => void; children: ReactNode }) {
  const ref = useRef<HTMLDialogElement>(null)
  useEffect(() => {
    const d = ref.current
    if (d && !d.open) d.showModal()
  }, [])
  return (
    <dialog ref={ref} className="modal" onClose={onCerrar} onCancel={onCerrar}>
      <div className="modal-cabecera">
        <h2>{titulo}</h2>
        <button type="button" className="btn-icono" onClick={onCerrar} aria-label="Cerrar">
          <X size={20} />
        </button>
      </div>
      <div className="modal-cuerpo">{children}</div>
    </dialog>
  )
}

export function Tarjeta({
  titulo,
  subtitulo,
  children,
  acciones,
  id,
  className = '',
}: {
  titulo?: string
  subtitulo?: string
  children: ReactNode
  acciones?: ReactNode
  id?: string
  className?: string
}) {
  return (
    <section className={`tarjeta ${className}`} id={id}>
      {(titulo || acciones) && (
        <div className="tarjeta-cabecera">
          {titulo && (
            <div>
              <h2>{titulo}</h2>
              {subtitulo && <p className="tarjeta-subtitulo">{subtitulo}</p>}
            </div>
          )}
          {acciones && <div className="acciones">{acciones}</div>}
        </div>
      )}
      {children}
    </section>
  )
}

export function Dato({ label, children }: { label: string; children: ReactNode }) {
  return (
    <div className="dato">
      <dt>{label}</dt>
      <dd>{children || '—'}</dd>
    </div>
  )
}

/** Título de página en mayúsculas con subtítulo y acciones a la derecha. */
export function PageHeader({
  titulo,
  subtitulo,
  acciones,
  volver,
}: {
  titulo: ReactNode
  subtitulo?: ReactNode
  acciones?: ReactNode
  volver?: { to: string; texto: string }
}) {
  return (
    <div className="page-header">
      <div>
        {volver && (
          <Link to={volver.to} className="volver">
            ← {volver.texto}
          </Link>
        )}
        <h1>{titulo}</h1>
        {subtitulo && <p className="page-subtitulo">{subtitulo}</p>}
      </div>
      {acciones && <div className="acciones">{acciones}</div>}
    </div>
  )
}

/** Tarjeta de número (KPI) con ícono. Si tiene `to`, es un link. */
export function StatTile({
  titulo,
  valor,
  icono: Icono,
  detalle,
  tono,
  to,
}: {
  titulo: string
  valor: ReactNode
  icono: LucideIcon
  detalle?: ReactNode
  tono?: 'aviso' | 'error'
  to?: string
}) {
  const contenido = (
    <>
      <div className="stat-fila">
        <span className="stat-titulo">{titulo}</span>
        <span className={`stat-icono ${tono ? `stat-icono-${tono}` : ''}`}>
          <Icono size={18} />
        </span>
      </div>
      <span className="stat-valor">{valor}</span>
      {detalle && <span className="stat-detalle">{detalle}</span>}
    </>
  )
  return to ? (
    <Link to={to} className="stat stat-link">
      {contenido}
    </Link>
  ) : (
    <div className="stat">{contenido}</div>
  )
}
