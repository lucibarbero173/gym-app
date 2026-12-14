import { BellRing, Play, Search, X } from 'lucide-react'
import { useEffect, useState } from 'react'
import { Link, useSearchParams } from 'react-router'
import { ApiError } from '../../api/client'
import { alertasApi, historialApi } from '../../api/historial'
import type { EjecucionAlertas } from '../../api/tipos'
import { Alerta, Cargando, PageHeader, Tarjeta, Vacio } from '../../components/ui'
import { fechaHora, textoAccion, textoEntidad } from '../../utils/formato'
import { avisarCambioNotificaciones } from '../../utils/notificaciones'
import { useCarga } from '../../utils/useCarga'

const TAMANIO = 30

/** Auditoría: qué cambió, quién lo hizo y cuándo. */
export function Historial() {
  const [params, setParams] = useSearchParams()
  const filtro = {
    desde: params.get('desde') ?? '',
    hasta: params.get('hasta') ?? '',
    usuarioId: params.get('usuario') ?? '',
    entidad: params.get('entidad') ?? '',
    texto: params.get('q') ?? '',
    socioId: params.get('socio') ?? '',
  }
  const pagina = Number(params.get('p') ?? '1')
  const [texto, setTexto] = useState(filtro.texto)

  useEffect(() => {
    const t = setTimeout(() => {
      if (texto !== filtro.texto) actualizar({ q: texto, p: '' })
    }, 350)
    return () => clearTimeout(t)
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [texto])

  function actualizar(cambios: Record<string, string>) {
    const nuevo = new URLSearchParams(params)
    for (const [k, v] of Object.entries(cambios)) {
      if (v) nuevo.set(k, v)
      else nuevo.delete(k)
    }
    setParams(nuevo, { replace: true })
  }

  const opciones = useCarga(() => historialApi.filtros(), [])
  const { datos, error, cargando } = useCarga(
    () =>
      historialApi.listar({
        desde: filtro.desde || undefined,
        hasta: filtro.hasta || undefined,
        usuarioId: filtro.usuarioId || undefined,
        entidad: filtro.entidad || undefined,
        texto: filtro.texto || undefined,
        socioId: filtro.socioId ? Number(filtro.socioId) : undefined,
        pagina,
        tamanioPagina: TAMANIO,
      }),
    [filtro.desde, filtro.hasta, filtro.usuarioId, filtro.entidad, filtro.texto, filtro.socioId, pagina],
  )

  const totalPaginas = datos ? Math.max(1, Math.ceil(datos.total / TAMANIO)) : 1
  const nombreSocio = filtro.socioId ? datos?.items.find((h) => String(h.socioId) === filtro.socioId)?.socio : null
  const hayFiltros = Object.values(filtro).some(Boolean)

  return (
    <>
      <PageHeader titulo="Historial" subtitulo="Qué cambió, quién lo hizo y cuándo" />

      <TarjetaAlertas />

      <div className="filtros filtros-historial">
        <div className="buscador">
          <Search size={18} aria-hidden />
          <input type="search" placeholder="Buscar en el detalle…" value={texto} onChange={(e) => setTexto(e.target.value)} aria-label="Buscar en el detalle" />
        </div>
        <label className="filtro-fecha">
          Desde
          <input type="date" value={filtro.desde} max={filtro.hasta || undefined} onChange={(e) => actualizar({ desde: e.target.value, p: '' })} />
        </label>
        <label className="filtro-fecha">
          Hasta
          <input type="date" value={filtro.hasta} min={filtro.desde || undefined} onChange={(e) => actualizar({ hasta: e.target.value, p: '' })} />
        </label>
        <select value={filtro.usuarioId} onChange={(e) => actualizar({ usuario: e.target.value, p: '' })} aria-label="Quién">
          <option value="">Cualquier persona</option>
          {opciones.datos?.usuarios.map((u) => (
            <option key={u.id} value={u.id}>
              {u.nombre} ({u.rol})
            </option>
          ))}
        </select>
        <select value={filtro.entidad} onChange={(e) => actualizar({ entidad: e.target.value, p: '' })} aria-label="Qué">
          <option value="">Todo</option>
          {opciones.datos?.entidades.map((e) => (
            <option key={e} value={e}>
              {textoEntidad(e)}
            </option>
          ))}
        </select>
      </div>
      {(filtro.socioId || hayFiltros) && (
        <div className="filtros-activos">
          {filtro.socioId && (
            <span className="chip">
              Socio: {nombreSocio ?? `#${filtro.socioId}`}
              <button className="btn-icono" onClick={() => actualizar({ socio: '', p: '' })} aria-label="Quitar filtro de socio">
                <X size={14} />
              </button>
            </span>
          )}
          <button
            className="btn-link"
            onClick={() => {
              setTexto('')
              setParams({}, { replace: true })
            }}
          >
            Limpiar filtros
          </button>
        </div>
      )}

      <Alerta>{error}</Alerta>
      {cargando && <Cargando />}
      {!cargando && datos?.items.length === 0 && <Vacio>No hay registros con esos filtros.</Vacio>}
      {!cargando && datos && datos.items.length > 0 && (
        <>
          <div className="tabla-contenedor">
            <table className="tabla tabla-historial">
              <thead>
                <tr>
                  <th>Cuándo</th>
                  <th>Quién</th>
                  <th>Qué</th>
                  <th>Detalle</th>
                </tr>
              </thead>
              <tbody>
                {datos.items.map((h) => (
                  <tr key={h.id}>
                    <td className="sin-salto">{fechaHora(h.fecha)}</td>
                    <td>{h.usuario ?? <span className="texto-suave">Sistema</span>}</td>
                    <td>
                      <strong>{textoEntidad(h.entidad)}</strong>
                      <div className="texto-suave">{textoAccion(h.accion)}</div>
                    </td>
                    <td>
                      {h.detalle}
                      {h.socioId && !filtro.socioId && (
                        <div>
                          <Link to={`/admin/socios/${h.socioId}`} className="texto-chico">
                            {h.socio}
                          </Link>
                        </div>
                      )}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
          <div className="paginacion">
            <button className="btn" disabled={pagina <= 1} onClick={() => actualizar({ p: String(pagina - 1) })}>
              ← Anterior
            </button>
            <span>
              Página {pagina} de {totalPaginas} · {datos.total} registros
            </span>
            <button className="btn" disabled={pagina >= totalPaginas} onClick={() => actualizar({ p: String(pagina + 1) })}>
              Siguiente →
            </button>
          </div>
        </>
      )}
    </>
  )
}

/** Estado del proceso diario de alertas, con el botón para correrlo a mano. */
function TarjetaAlertas() {
  const { datos, setDatos } = useCarga(() => alertasApi.ejecuciones(1), [])
  const [corriendo, setCorriendo] = useState(false)
  const [mensaje, setMensaje] = useState<{ tipo: 'ok' | 'error'; texto: string } | null>(null)
  const ultima: EjecucionAlertas | undefined = datos?.[0]

  const correr = async () => {
    setCorriendo(true)
    setMensaje(null)
    try {
      const r = await alertasApi.ejecutar()
      setDatos([r])
      avisarCambioNotificaciones()
      setMensaje(
        r.error
          ? { tipo: 'error', texto: `Falló: ${r.error}` }
          : { tipo: 'ok', texto: r.generadas === 0 ? 'Listo: no había avisos nuevos.' : `Listo: ${r.generadas} ${r.generadas === 1 ? 'aviso nuevo o actualizado' : 'avisos nuevos o actualizados'}.` },
      )
    } catch (e) {
      setMensaje({ tipo: 'error', texto: e instanceof ApiError ? e.message : 'No se pudo correr el proceso.' })
    } finally {
      setCorriendo(false)
    }
  }

  return (
    <Tarjeta
      className="tarjeta-alertas"
      acciones={
        <button className="btn" onClick={correr} disabled={corriendo}>
          <Play size={16} /> {corriendo ? 'Corriendo…' : 'Correr alertas ahora'}
        </button>
      }
    >
      <div className="alertas-estado">
        <BellRing size={20} aria-hidden />
        <div>
          <strong>Alertas automáticas</strong>
          <p className="texto-suave">
            {!ultima
              ? 'Todavía no corrieron. Corren solas todos los días a las 8.'
              : `Última corrida: ${fechaHora(ultima.inicio)}${ultima.manual ? ' (a mano)' : ''} · ${
                  ultima.error ? 'con error' : `${ultima.generadas} ${ultima.generadas === 1 ? 'aviso' : 'avisos'}`
                }. Corren solas todos los días a las 8; correrlas de nuevo no repite avisos.`}
          </p>
        </div>
      </div>
      {mensaje && <Alerta tipo={mensaje.tipo}>{mensaje.texto}</Alerta>}
    </Tarjeta>
  )
}
