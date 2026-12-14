import { Check, Pencil, Plus, Users, X } from 'lucide-react'
import { createElement, useState } from 'react'
import { Link, useSearchParams } from 'react-router'
import { gamificacionApi } from '../../api/gamificacion'
import type { Canje, Desafio, EstadoCanje, Medalla, Premio } from '../../api/tipos'
import { Alerta, Badge, Cargando, PageHeader, Tarjeta, Vacio } from '../../components/ui'
import { fecha, fechaHora, hoyISO } from '../../utils/formato'
import {
  iconoMedalla,
  puntosTexto,
  textoEstadoDesafio,
  textoTipoDesafio,
  textoTipoMedalla,
  tonoEstadoCanje,
  unidad,
  unidadMedalla,
} from '../../utils/gamificacion'
import { useCarga } from '../../utils/useCarga'
import { useEnvio } from '../../utils/useEnvio'
import { CancelarCanjeModal, CumplidosModal, DesafioModal, MedallaModal, PremioModal } from './GamificacionModales'

const pestanias = [
  ['canjes', 'Canjes'],
  ['ranking', 'Ranking'],
  ['desafios', 'Desafíos'],
  ['premios', 'Premios'],
  ['medallas', 'Medallas'],
] as const
type Pestania = (typeof pestanias)[number][0]

export function Gamificacion() {
  const [params, setParams] = useSearchParams()
  const tab = (pestanias.find(([k]) => k === params.get('tab'))?.[0] ?? 'canjes') as Pestania
  return (
    <>
      <PageHeader titulo="Gamificación" subtitulo="Puntos, medallas, desafíos y premios para que los socios vengan más" />
      <div className="pestanias" role="tablist">
        {pestanias.map(([k, texto]) => (
          <button key={k} role="tab" aria-selected={tab === k} className={tab === k ? 'activa' : ''} onClick={() => setParams(k === 'canjes' ? {} : { tab: k }, { replace: true })}>
            {texto}
          </button>
        ))}
      </div>
      {tab === 'canjes' && <Canjes />}
      {tab === 'ranking' && <RankingAdmin />}
      {tab === 'desafios' && <Desafios />}
      {tab === 'premios' && <Premios />}
      {tab === 'medallas' && <Medallas />}
    </>
  )
}

function Canjes() {
  const [estado, setEstado] = useState<EstadoCanje | ''>('Pendiente')
  const { datos, error, cargando, recargar } = useCarga(() => gamificacionApi.canjes(estado || undefined), [estado])
  const [cancelando, setCancelando] = useState<Canje | null>(null)
  const envio = useEnvio()

  function entregar(c: Canje) {
    envio.ejecutar(async () => {
      await gamificacionApi.entregar(c.id)
      recargar()
    })
  }

  return (
    <>
      <div className="filtros">
        <select value={estado} onChange={(e) => setEstado(e.target.value as EstadoCanje | '')} aria-label="Estado">
          <option value="Pendiente">Pendientes</option>
          <option value="Entregado">Entregados</option>
          <option value="Cancelado">Cancelados</option>
          <option value="">Todos</option>
        </select>
      </div>
      <Alerta>{error ?? envio.error}</Alerta>
      {cargando && !datos && <Cargando />}
      {datos &&
        (datos.length === 0 ? (
          <Vacio>{estado === 'Pendiente' ? 'No hay canjes para entregar.' : 'No hay canjes.'}</Vacio>
        ) : (
          <div className="tabla-contenedor">
            <table className="tabla">
              <thead>
                <tr>
                  <th>Pedido</th>
                  <th>Socio</th>
                  <th>Premio</th>
                  <th className="numero">Puntos</th>
                  <th>Estado</th>
                  <th />
                </tr>
              </thead>
              <tbody>
                {datos.map((c) => (
                  <tr key={c.id}>
                    <td className="sin-salto">{fechaHora(c.fechaSolicitud)}</td>
                    <td>
                      <Link to={`/admin/socios/${c.socioId}`}>{c.socio}</Link>
                    </td>
                    <td>{c.premio}</td>
                    <td className="numero">{c.puntos.toLocaleString('es-AR')}</td>
                    <td>
                      <Badge tono={tonoEstadoCanje[c.estado]}>{c.estado}</Badge>
                      {c.estado !== 'Pendiente' && c.fechaResolucion && <div className="texto-suave texto-chico">{fechaHora(c.fechaResolucion)}</div>}
                      {c.motivoCancelacion && <div className="texto-suave texto-chico">{c.motivoCancelacion}</div>}
                    </td>
                    <td className="acciones-fila">
                      {c.estado === 'Pendiente' && (
                        <>
                          <button className="btn btn-chico btn-primario" onClick={() => entregar(c)} disabled={envio.enviando}>
                            <Check size={14} /> Entregado
                          </button>
                          <button className="btn btn-chico" onClick={() => setCancelando(c)} disabled={envio.enviando}>
                            <X size={14} /> Cancelar
                          </button>
                        </>
                      )}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        ))}
      {cancelando && (
        <CancelarCanjeModal
          canje={cancelando}
          onCerrar={() => setCancelando(null)}
          onListo={() => {
            setCancelando(null)
            recargar()
          }}
        />
      )}
    </>
  )
}

function RankingAdmin() {
  const [esteMes] = useState(() => hoyISO().slice(0, 7))
  const [mes, setMes] = useState(esteMes)
  const { datos, error, cargando } = useCarga(() => gamificacionApi.ranking(mes), [mes])
  return (
    <Tarjeta
      titulo="Ranking del mes"
      subtitulo="Puntos ganados en el mes por los socios activos. No aparecen los que eligieron no participar."
      acciones={<input type="month" value={mes} max={esteMes} onChange={(e) => setMes(e.target.value || esteMes)} aria-label="Mes del ranking" />}
    >
      <Alerta>{error}</Alerta>
      {cargando && !datos && <Cargando />}
      {datos &&
        (datos.filas.length === 0 ? (
          <Vacio>Nadie sumó puntos ese mes.</Vacio>
        ) : (
          <ol className="ranking">
            {datos.filas.map((f) => (
              <li key={f.socioId}>
                <span className={`ranking-puesto puesto-${f.puesto}`}>{f.puesto}</span>
                <Link className="ranking-nombre" to={`/admin/socios/${f.socioId}`}>
                  {f.nombre}
                </Link>
                <span className="ranking-puntos">{f.puntos.toLocaleString('es-AR')}</span>
              </li>
            ))}
          </ol>
        ))}
    </Tarjeta>
  )
}

function Desafios() {
  const { datos, error, cargando, recargar } = useCarga(() => gamificacionApi.desafios(), [])
  const [editando, setEditando] = useState<Desafio | 'nuevo' | null>(null)
  const [viendo, setViendo] = useState<Desafio | null>(null)
  return (
    <>
      <div className="filtros">
        <p className="texto-suave chico filtros-texto">
          Desafíos individuales: participan todos los socios y cada uno que llega a la meta gana los puntos. Las visitas cuentan un día por vez.
        </p>
        <button className="btn btn-primario" onClick={() => setEditando('nuevo')}>
          <Plus size={18} /> Nuevo desafío
        </button>
      </div>
      <Alerta>{error}</Alerta>
      {cargando && !datos && <Cargando />}
      {datos &&
        (datos.length === 0 ? (
          <Vacio>Todavía no hay desafíos. Probá con uno simple: “Vení 12 días este mes”.</Vacio>
        ) : (
          <div className="tabla-contenedor">
            <table className="tabla">
              <thead>
                <tr>
                  <th>Desafío</th>
                  <th>Meta</th>
                  <th className="ocultar-movil">Fechas</th>
                  <th className="numero">Premio</th>
                  <th>Estado</th>
                  <th className="numero">Cumplido por</th>
                  <th />
                </tr>
              </thead>
              <tbody>
                {datos.map((d) => (
                  <tr key={d.id} className={d.activo ? undefined : 'fila-inactiva'}>
                    <td>
                      <strong>{d.nombre}</strong>
                      {d.descripcion && <div className="texto-suave texto-chico">{d.descripcion}</div>}
                    </td>
                    <td className="sin-salto">{unidad(d.meta, textoTipoDesafio[d.tipo])}</td>
                    <td className="ocultar-movil sin-salto">
                      {fecha(d.fechaInicio)} al {fecha(d.fechaFin)}
                    </td>
                    <td className="numero sin-salto">{puntosTexto(d.puntosPremio)}</td>
                    <td>{d.activo ? <Badge tono={d.estado === 'EnCurso' ? 'info' : 'neutro'}>{textoEstadoDesafio[d.estado]}</Badge> : <Badge tono="neutro">Desactivado</Badge>}</td>
                    <td className="numero">
                      {d.cumplidos > 0 ? (
                        <button className="btn-link" onClick={() => setViendo(d)}>
                          <Users size={14} aria-hidden /> {d.cumplidos}
                        </button>
                      ) : (
                        0
                      )}
                    </td>
                    <td>
                      <button className="btn-icono" onClick={() => setEditando(d)} aria-label={`Editar ${d.nombre}`}>
                        <Pencil size={16} />
                      </button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        ))}
      {editando && (
        <DesafioModal
          desafio={editando === 'nuevo' ? null : editando}
          onCerrar={() => setEditando(null)}
          onListo={() => {
            setEditando(null)
            recargar()
          }}
        />
      )}
      {viendo && <CumplidosModal desafio={viendo} onCerrar={() => setViendo(null)} />}
    </>
  )
}

function Premios() {
  const { datos, error, cargando, recargar } = useCarga(() => gamificacionApi.premios(), [])
  const [editando, setEditando] = useState<Premio | 'nuevo' | null>(null)
  return (
    <>
      <div className="filtros">
        <p className="texto-suave chico filtros-texto">
          El socio pide el canje desde la app y se le descuentan los puntos; lo retira en recepción y acá lo marcás como entregado. Si el premio es un
          descuento, aplicalo al cargarle la cuota.
        </p>
        <button className="btn btn-primario" onClick={() => setEditando('nuevo')}>
          <Plus size={18} /> Nuevo premio
        </button>
      </div>
      <Alerta>{error}</Alerta>
      {cargando && !datos && <Cargando />}
      {datos &&
        (datos.length === 0 ? (
          <Vacio>Todavía no hay premios.</Vacio>
        ) : (
          <div className="tabla-contenedor">
            <table className="tabla">
              <thead>
                <tr>
                  <th>Premio</th>
                  <th className="numero">Costo</th>
                  <th className="numero">Stock</th>
                  <th>Estado</th>
                  <th />
                </tr>
              </thead>
              <tbody>
                {datos.map((p) => (
                  <tr key={p.id} className={p.activo ? undefined : 'fila-inactiva'}>
                    <td>
                      <strong>{p.nombre}</strong>
                      {p.descripcion && <div className="texto-suave texto-chico">{p.descripcion}</div>}
                    </td>
                    <td className="numero sin-salto">{puntosTexto(p.costoPuntos)}</td>
                    <td className="numero">{p.stock === null ? 'Sin límite' : p.stock === 0 ? <Badge tono="aviso">Agotado</Badge> : p.stock}</td>
                    <td>{p.activo ? <Badge tono="ok">Activo</Badge> : <Badge tono="neutro">Desactivado</Badge>}</td>
                    <td>
                      <button className="btn-icono" onClick={() => setEditando(p)} aria-label={`Editar ${p.nombre}`}>
                        <Pencil size={16} />
                      </button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        ))}
      {editando && (
        <PremioModal
          premio={editando === 'nuevo' ? null : editando}
          onCerrar={() => setEditando(null)}
          onListo={() => {
            setEditando(null)
            recargar()
          }}
        />
      )}
    </>
  )
}

function Medallas() {
  const { datos, error, cargando, recargar } = useCarga(() => gamificacionApi.medallas(), [])
  const [editando, setEditando] = useState<Medalla | 'nueva' | null>(null)
  return (
    <>
      <div className="filtros">
        <p className="texto-suave chico filtros-texto">
          Se ganan solas con la actividad del socio. Si cambiás el umbral, las que ya se ganaron quedan. La racha cuenta semanas seguidas cumpliendo la meta
          de días del socio (o 2 si no fijó una).
        </p>
        <button className="btn btn-primario" onClick={() => setEditando('nueva')}>
          <Plus size={18} /> Nueva medalla
        </button>
      </div>
      <Alerta>{error}</Alerta>
      {cargando && !datos && <Cargando />}
      {datos && (
        <div className="tabla-contenedor">
          <table className="tabla">
            <thead>
              <tr>
                <th>Medalla</th>
                <th className="ocultar-movil">Tipo</th>
                <th>Se gana con</th>
                <th className="numero">Puntos</th>
                <th className="numero">Ganadas</th>
                <th />
              </tr>
            </thead>
            <tbody>
              {datos.map((m) => (
                <tr key={m.id} className={m.activa ? undefined : 'fila-inactiva'}>
                  <td>
                    <span className="medalla-celda">
                      <span className="medalla-icono chico" aria-hidden>
                        {createElement(iconoMedalla[m.tipo], { size: 16 })}
                      </span>
                      <span>
                        <strong>{m.nombre}</strong> {!m.activa && <Badge tono="neutro">Desactivada</Badge>}
                        <div className="texto-suave texto-chico">{m.descripcion}</div>
                      </span>
                    </span>
                  </td>
                  <td className="ocultar-movil">{textoTipoMedalla[m.tipo]}</td>
                  <td className="sin-salto">{unidad(m.umbral, unidadMedalla[m.tipo])}</td>
                  <td className="numero">{m.puntos}</td>
                  <td className="numero">{m.ganadas}</td>
                  <td>
                    <button className="btn-icono" onClick={() => setEditando(m)} aria-label={`Editar ${m.nombre}`}>
                      <Pencil size={16} />
                    </button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
      {editando && (
        <MedallaModal
          medalla={editando === 'nueva' ? null : editando}
          onCerrar={() => setEditando(null)}
          onListo={() => {
            setEditando(null)
            recargar()
          }}
        />
      )}
    </>
  )
}
