import { Bell, CheckCheck } from 'lucide-react'
import { createElement, useCallback, useEffect, useRef, useState } from 'react'
import { Link, useLocation, useNavigate } from 'react-router'
import { notificacionesApi } from '../api/notificaciones'
import type { Notificacion } from '../api/tipos'
import { avisarCambioNotificaciones, escucharCambioNotificaciones, haceCuanto, iconoNotificacion } from '../utils/notificaciones'

const CADA_MS = 2 * 60 * 1000

/** Campanita de la barra superior: cantidad sin leer y las últimas notificaciones. */
export function Campanita({ rutaTodas }: { rutaTodas: string }) {
  const [sinLeer, setSinLeer] = useState(0)
  const [abierto, setAbierto] = useState(false)
  const [items, setItems] = useState<Notificacion[] | null>(null)
  const [ahora, setAhora] = useState(() => Date.now())
  const ref = useRef<HTMLDivElement>(null)
  const { pathname } = useLocation()
  const navigate = useNavigate()

  const contar = useCallback(() => {
    notificacionesApi.cantidad().then((r) => setSinLeer(r.sinLeer)).catch(() => {})
  }, [])

  // Al cambiar de pantalla, cada 2 minutos y cuando otra parte de la app avisa que cambió algo.
  useEffect(() => {
    contar()
  }, [contar, pathname])
  useEffect(() => {
    const id = window.setInterval(contar, CADA_MS)
    const dejar = escucharCambioNotificaciones(contar)
    return () => {
      window.clearInterval(id)
      dejar()
    }
  }, [contar])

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

  const abrir = () => {
    if (abierto) return setAbierto(false)
    setAbierto(true)
    setAhora(Date.now())
    notificacionesApi
      .listar({ tamanioPagina: 8 })
      .then((p) => setItems(p.items))
      .catch(() => setItems([]))
  }

  const ir = async (n: Notificacion) => {
    setAbierto(false)
    if (!n.leida) {
      await notificacionesApi.marcarLeida(n.id).catch(() => {})
      setItems((xs) => xs?.map((x) => (x.id === n.id ? { ...x, leida: true } : x)) ?? null)
      avisarCambioNotificaciones()
    }
    if (n.link) navigate(n.link)
  }

  const leerTodas = async () => {
    await notificacionesApi.leerTodas().catch(() => {})
    setItems((xs) => xs?.map((x) => ({ ...x, leida: true })) ?? null)
    setSinLeer(0)
    avisarCambioNotificaciones()
  }

  return (
    <div className="campanita" ref={ref}>
      <button
        className="btn-icono campanita-boton"
        onClick={abrir}
        aria-haspopup="dialog"
        aria-expanded={abierto}
        aria-label={sinLeer ? `Notificaciones: ${sinLeer} sin leer` : 'Notificaciones'}
      >
        <Bell size={21} />
        {sinLeer > 0 && <span className="campanita-cantidad">{sinLeer > 99 ? '99+' : sinLeer}</span>}
      </button>

      {abierto && (
        <div className="campanita-panel" role="dialog" aria-label="Notificaciones">
          <div className="campanita-cabecera">
            <strong>Notificaciones</strong>
            {sinLeer > 0 && (
              <button className="btn-link" onClick={leerTodas}>
                <CheckCheck size={15} /> Marcar todas como leídas
              </button>
            )}
          </div>
          <div className="campanita-lista">
            {items === null && <p className="texto-suave campanita-vacio">Cargando…</p>}
            {items?.length === 0 && <p className="texto-suave campanita-vacio">No tenés notificaciones.</p>}
            {items?.map((n) => (
              <ItemNotificacion key={n.id} n={n} ahora={ahora} onClick={() => ir(n)} />
            ))}
          </div>
          <Link to={rutaTodas} className="campanita-pie" onClick={() => setAbierto(false)}>
            Ver todas
          </Link>
        </div>
      )}
    </div>
  )
}

export function ItemNotificacion({ n, ahora, onClick }: { n: Notificacion; ahora: number; onClick: () => void }) {
  return (
    <button className={`notificacion ${n.leida ? '' : 'sin-leer'}`} onClick={onClick}>
      <span className={`notificacion-icono tipo-${n.tipo}`}>
        {createElement(iconoNotificacion(n.tipo), { size: 17 })}
      </span>
      <span className="notificacion-texto">
        <span className="notificacion-titulo">{n.titulo}</span>
        <span className="notificacion-mensaje">{n.mensaje}</span>
        <span className="notificacion-fecha">{haceCuanto(n.fecha, ahora)}</span>
      </span>
      {!n.leida && <span className="notificacion-punto" aria-label="Sin leer" />}
    </button>
  )
}
