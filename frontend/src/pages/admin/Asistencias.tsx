import { DoorOpen, LogIn, LogOut, Users, XCircle } from 'lucide-react'
import { useState } from 'react'
import { Link, useSearchParams } from 'react-router'
import { asistenciasApi } from '../../api/acceso'
import type { ResultadoAcceso } from '../../api/tipos'
import { Alerta, Badge, Cargando, PageHeader, StatTile, Vacio } from '../../components/ui'
import { duracion, fechaHora, hoyISO, primerDiaMesISO } from '../../utils/formato'
import { mensajeError, useCarga } from '../../utils/useCarga'
import { useOcupacion } from '../../utils/useOcupacion'
import { MapaConcurrencia } from './MapaConcurrencia'
import { IngresoManualModal } from './IngresoManualModal'

type Pestania = 'adentro' | 'historial' | 'rechazos' | 'horarios'
const pestanias: { id: Pestania; texto: string }[] = [
  { id: 'adentro', texto: 'Adentro ahora' },
  { id: 'historial', texto: 'Historial' },
  { id: 'rechazos', texto: 'Rechazos' },
  { id: 'horarios', texto: 'Horarios' },
]

const hora = (iso: string) => new Date(iso).toLocaleTimeString('es-AR', { hour: '2-digit', minute: '2-digit' })

export function Asistencias() {
  const [params, setParams] = useSearchParams()
  const pestania = (params.get('ver') as Pestania) ?? 'adentro'
  const [ultimos, setUltimos] = useState<(ResultadoAcceso & { hora: string; clave: number })[]>([])
  const [version, setVersion] = useState(0)

  // Cada entrada/salida/rechazo llega en vivo: se suma al feed y se refresca la lista.
  const { ocupacion, conectado } = useOcupacion((r) => {
    setUltimos((u) => [{ ...r, hora: new Date().toISOString(), clave: Date.now() + Math.random() }, ...u].slice(0, 6))
    setVersion((v) => v + 1)
  })

  function cambiar(p: Pestania) {
    const n = new URLSearchParams(params)
    n.set('ver', p)
    setParams(n, { replace: true })
  }

  return (
    <>
      <PageHeader titulo="Asistencias" subtitulo="Ingresos, egresos y control de acceso" />
      <div className="grilla-stats">
        <StatTile
          titulo="Adentro ahora"
          valor={ocupacion ? ocupacion.adentro : '—'}
          icono={Users}
          detalle={
            <span className={`en-vivo ${conectado ? 'on' : ''}`}>
              {conectado ? 'En vivo' : 'Sin conexión'}
              {ocupacion && ` · capacidad ${ocupacion.capacidad}`}
            </span>
          }
        />
      </div>

      {ultimos.length > 0 && (
        <section className="tarjeta feed-accesos" aria-live="polite">
          <h3>Últimos movimientos</h3>
          <ul>
            {ultimos.map((r) => (
              <li key={r.clave} className={`feed-${r.tipo.toLowerCase()}`}>
                {r.tipo === 'Entrada' ? <LogIn size={16} /> : r.tipo === 'Salida' ? <LogOut size={16} /> : <XCircle size={16} />}
                <span className="feed-hora">{hora(r.hora)}</span>
                <strong>{r.socioNombre ?? 'Desconocido'}</strong>
                <span className="texto-suave">{r.tipo === 'Rechazado' ? r.motivos.join(' · ') : r.tipo}</span>
              </li>
            ))}
          </ul>
        </section>
      )}

      <div className="pestanias" role="tablist">
        {pestanias.map((p) => (
          <button key={p.id} role="tab" aria-selected={pestania === p.id} className={pestania === p.id ? 'activa' : ''} onClick={() => cambiar(p.id)}>
            {p.texto}
          </button>
        ))}
      </div>

      {pestania === 'adentro' && <Adentro version={version} />}
      {pestania === 'historial' && <Historial />}
      {pestania === 'rechazos' && <Rechazos version={version} />}
      {pestania === 'horarios' && <Horarios />}
    </>
  )
}

function Adentro({ version }: { version: number }) {
  const { datos, error, cargando, recargar } = useCarga(() => asistenciasApi.adentro(), [version])
  const [aviso, setAviso] = useState<string | null>(null)
  const [manual, setManual] = useState(false)

  async function salida(id: number) {
    setAviso(null)
    try {
      await asistenciasApi.salida(id)
      recargar()
    } catch (e) {
      setAviso(mensajeError(e))
    }
  }

  return (
    <>
      <div className="fila-entre barra-acciones">
        <span className="texto-suave">Las salidas sin registrar se cierran solas a las 3 horas.</span>
        <button className="btn btn-primario" onClick={() => setManual(true)}>
          <DoorOpen size={18} /> Ingreso manual
        </button>
      </div>
      <Alerta>{error ?? aviso}</Alerta>
      {cargando && !datos && <Cargando />}
      {datos && datos.length === 0 && <Vacio>No hay nadie adentro en este momento.</Vacio>}
      {datos && datos.length > 0 && (
        <div className="tabla-contenedor">
          <table className="tabla">
            <thead>
              <tr>
                <th>Socio</th>
                <th>Entró</th>
                <th>Tiempo</th>
                <th>Método</th>
                <th></th>
              </tr>
            </thead>
            <tbody>
              {datos.map((a) => (
                <tr key={a.id}>
                  <td>
                    <Link to={`/admin/socios/${a.socioId}`}>{a.socioNombre}</Link>
                    <div className="texto-suave">DNI {a.socioDni}</div>
                  </td>
                  <td>{hora(a.fechaEntrada)}</td>
                  <td>{duracion(a.minutosAdentro)}</td>
                  <td>
                    {a.metodo}
                    {a.dispositivo && <div className="texto-suave">{a.dispositivo}</div>}
                  </td>
                  <td className="acciones">
                    <button className="btn btn-chico" onClick={() => salida(a.id)}>
                      Registrar salida
                    </button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
      {manual && (
        <IngresoManualModal
          onCerrar={() => setManual(false)}
          onListo={() => {
            setManual(false)
            recargar()
          }}
        />
      )}
    </>
  )
}

function useRango() {
  const [params, setParams] = useSearchParams()
  const desde = params.get('desde') ?? primerDiaMesISO()
  const hasta = params.get('hasta') ?? hoyISO()
  function filtro(k: string, v: string) {
    const n = new URLSearchParams(params)
    if (v) n.set(k, v)
    else n.delete(k)
    n.delete('pagina')
    setParams(n, { replace: true })
  }
  const controles = (
    <div className="filtros">
      <label>
        Desde <input type="date" value={desde} onChange={(e) => filtro('desde', e.target.value)} />
      </label>
      <label>
        Hasta <input type="date" value={hasta} onChange={(e) => filtro('hasta', e.target.value)} />
      </label>
    </div>
  )
  return { desde, hasta, controles, params, setParams }
}

function Historial() {
  const { desde, hasta, controles, params, setParams } = useRango()
  const pagina = Number(params.get('pagina') ?? 1)
  const { datos, error, cargando } = useCarga(() => asistenciasApi.listar({ desde, hasta, pagina }), [desde, hasta, pagina])
  const paginas = datos ? Math.max(1, Math.ceil(datos.total / datos.tamanioPagina)) : 1

  function irA(p: number) {
    const n = new URLSearchParams(params)
    n.set('pagina', String(p))
    setParams(n, { replace: true })
  }

  return (
    <>
      {controles}
      <Alerta>{error}</Alerta>
      {cargando && !datos && <Cargando />}
      {datos && datos.items.length === 0 && <Vacio>No hay visitas en el período.</Vacio>}
      {datos && datos.items.length > 0 && (
        <>
          <p className="texto-suave">{datos.total} visitas</p>
          <div className="tabla-contenedor">
            <table className="tabla">
              <thead>
                <tr>
                  <th>Entrada</th>
                  <th>Salida</th>
                  <th>Socio</th>
                  <th>Tiempo</th>
                  <th>Método</th>
                </tr>
              </thead>
              <tbody>
                {datos.items.map((a) => (
                  <tr key={a.id}>
                    <td>{fechaHora(a.fechaEntrada)}</td>
                    <td>
                      {a.fechaSalida ? hora(a.fechaSalida) : <Badge tono="ok">Adentro</Badge>}
                      {a.salidaAutomatica && <div className="texto-suave">Automática</div>}
                    </td>
                    <td>
                      <Link to={`/admin/socios/${a.socioId}`}>{a.socioNombre}</Link>
                    </td>
                    <td>{duracion(a.minutosAdentro)}</td>
                    <td>
                      {a.metodo}
                      {a.dispositivo && <div className="texto-suave">{a.dispositivo}</div>}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
          {paginas > 1 && (
            <div className="paginacion">
              <button className="btn btn-chico" disabled={pagina <= 1} onClick={() => irA(pagina - 1)}>
                Anterior
              </button>
              <span className="texto-suave">
                Página {pagina} de {paginas}
              </span>
              <button className="btn btn-chico" disabled={pagina >= paginas} onClick={() => irA(pagina + 1)}>
                Siguiente
              </button>
            </div>
          )}
        </>
      )}
    </>
  )
}

function Rechazos({ version }: { version: number }) {
  const { desde, hasta, controles } = useRango()
  const { datos, error, cargando } = useCarga(() => asistenciasApi.rechazos({ desde, hasta }), [desde, hasta, version])
  return (
    <>
      {controles}
      <Alerta>{error}</Alerta>
      {cargando && !datos && <Cargando />}
      {datos && datos.length === 0 && <Vacio>No hubo accesos rechazados en el período.</Vacio>}
      {datos && datos.length > 0 && (
        <div className="tabla-contenedor">
          <table className="tabla">
            <thead>
              <tr>
                <th>Fecha</th>
                <th>Socio</th>
                <th>Motivo</th>
                <th>Método</th>
              </tr>
            </thead>
            <tbody>
              {datos.map((r) => (
                <tr key={r.id}>
                  <td>{fechaHora(r.fecha)}</td>
                  <td>
                    {r.socioId ? <Link to={`/admin/socios/${r.socioId}`}>{r.socioNombre}</Link> : <span className="texto-suave">{r.dniIngresado ? `DNI ${r.dniIngresado}` : 'Desconocido'}</span>}
                  </td>
                  <td>{r.motivos.split(' | ').map((m) => <div key={m}>{m}</div>)}</td>
                  <td>
                    {r.metodo}
                    {r.dispositivo && <div className="texto-suave">{r.dispositivo}</div>}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </>
  )
}

function Horarios() {
  const [semanas, setSemanas] = useState(4)
  const { datos, error, cargando } = useCarga(() => asistenciasApi.concurrencia(semanas), [semanas])
  return (
    <section className="tarjeta">
      <div className="tarjeta-cabecera">
        <div>
          <h2>Horarios más concurridos</h2>
          <p className="texto-suave">Promedio de personas que entran por día y hora</p>
        </div>
        <select className="select-compacto" value={semanas} onChange={(e) => setSemanas(Number(e.target.value))} aria-label="Período">
          <option value={4}>Últimas 4 semanas</option>
          <option value={8}>Últimas 8 semanas</option>
          <option value={12}>Últimas 12 semanas</option>
        </select>
      </div>
      <Alerta>{error}</Alerta>
      {cargando && !datos && <Cargando />}
      {datos && <MapaConcurrencia datos={datos} />}
    </section>
  )
}
