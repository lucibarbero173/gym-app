import { CheckCheck } from 'lucide-react'
import { useState } from 'react'
import { useNavigate, useSearchParams } from 'react-router'
import { notificacionesApi } from '../api/notificaciones'
import type { Notificacion } from '../api/tipos'
import { ItemNotificacion } from '../components/Campanita'
import { Alerta, Cargando, PageHeader, Vacio } from '../components/ui'
import { avisarCambioNotificaciones } from '../utils/notificaciones'
import { useCarga } from '../utils/useCarga'

const TAMANIO = 20

/** Todas las notificaciones del usuario (la misma pantalla para los tres roles). */
export function Notificaciones() {
  const [params, setParams] = useSearchParams()
  const pagina = Number(params.get('p') ?? '1')
  const soloSinLeer = params.get('f') === 'sin-leer'
  const [ahora] = useState(() => Date.now())
  const navigate = useNavigate()
  const { datos, error, cargando, setDatos } = useCarga(
    () => notificacionesApi.listar({ pagina, tamanioPagina: TAMANIO, soloSinLeer }),
    [pagina, soloSinLeer],
  )

  const marcar = (cambio: (n: Notificacion) => Notificacion) => datos && setDatos({ ...datos, items: datos.items.map(cambio) })

  const abrir = async (n: Notificacion) => {
    if (!n.leida) {
      await notificacionesApi.marcarLeida(n.id).catch(() => {})
      marcar((x) => (x.id === n.id ? { ...x, leida: true } : x))
      avisarCambioNotificaciones()
    }
    if (n.link) navigate(n.link)
  }

  const leerTodas = async () => {
    await notificacionesApi.leerTodas()
    marcar((x) => ({ ...x, leida: true }))
    avisarCambioNotificaciones()
  }

  const totalPaginas = datos ? Math.max(1, Math.ceil(datos.total / TAMANIO)) : 1
  const hayNoLeidas = datos?.items.some((n) => !n.leida)

  return (
    <>
      <PageHeader
        titulo="Notificaciones"
        subtitulo="Avisos del gimnasio. Se borran solas a los 90 días de leídas."
        acciones={
          hayNoLeidas && (
            <button className="btn" onClick={leerTodas}>
              <CheckCheck size={16} /> Marcar todas como leídas
            </button>
          )
        }
      />
      <div className="pestanias" role="tablist">
        <button role="tab" aria-selected={!soloSinLeer} className={!soloSinLeer ? 'activa' : ''} onClick={() => setParams({}, { replace: true })}>
          Todas
        </button>
        <button role="tab" aria-selected={soloSinLeer} className={soloSinLeer ? 'activa' : ''} onClick={() => setParams({ f: 'sin-leer' }, { replace: true })}>
          Sin leer
        </button>
      </div>
      <Alerta>{error}</Alerta>
      {cargando && <Cargando />}
      {!cargando && datos?.items.length === 0 && <Vacio>{soloSinLeer ? 'Estás al día: no tenés avisos sin leer.' : 'Todavía no tenés notificaciones.'}</Vacio>}
      {!cargando && datos && datos.items.length > 0 && (
        <>
          <div className="tarjeta lista-notificaciones">
            {datos.items.map((n) => (
              <ItemNotificacion key={n.id} n={n} ahora={ahora} onClick={() => abrir(n)} />
            ))}
          </div>
          {totalPaginas > 1 && (
            <div className="paginacion">
              <button className="btn" disabled={pagina <= 1} onClick={() => setParams({ ...(soloSinLeer ? { f: 'sin-leer' } : {}), p: String(pagina - 1) })}>
                ← Anterior
              </button>
              <span className="texto-suave">
                Página {pagina} de {totalPaginas}
              </span>
              <button className="btn" disabled={pagina >= totalPaginas} onClick={() => setParams({ ...(soloSinLeer ? { f: 'sin-leer' } : {}), p: String(pagina + 1) })}>
                Siguiente →
              </button>
            </div>
          )}
        </>
      )}
    </>
  )
}
