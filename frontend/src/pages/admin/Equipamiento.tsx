import { Check, ImageIcon, Plus, Search, Wrench } from 'lucide-react'
import { useState } from 'react'
import { Link, useNavigate, useSearchParams } from 'react-router'
import { equipamientoApi } from '../../api/equipamiento'
import type { CategoriaEquipo, EstadoEquipo, Falla, TareaMantenimiento } from '../../api/tipos'
import { Alerta, Badge, Cargando, PageHeader, Vacio } from '../../components/ui'
import { abrirArchivoPrivado } from '../../utils/archivoPrivado'
import {
  categoriasEquipo,
  marcaModelo,
  textoCategoria,
  textoEstadoEquipo,
  textoEstadoFalla,
  textoGravedad,
  tonoEstadoEquipo,
  tonoEstadoFalla,
  vencimientoTarea,
} from '../../utils/equipamiento'
import { fecha, fechaHora, pesos } from '../../utils/formato'
import { useCarga } from '../../utils/useCarga'
import { EquipoModal, RealizadoModal, RepararModal, ResolverFallaModal } from './EquipamientoModales'

const pestanias = [
  ['inventario', 'Inventario'],
  ['fallas', 'Fallas'],
  ['mantenimiento', 'Mantenimiento'],
] as const

export function Equipamiento() {
  const [params, setParams] = useSearchParams()
  const tab = pestanias.find(([k]) => k === params.get('tab'))?.[0] ?? 'inventario'
  return (
    <>
      <PageHeader titulo="Equipamiento" subtitulo="Máquinas y elementos, sus fallas y su mantenimiento" />
      <div className="pestanias" role="tablist">
        {pestanias.map(([k, texto]) => (
          <button key={k} role="tab" aria-selected={tab === k} className={tab === k ? 'activa' : ''} onClick={() => setParams(k === 'inventario' ? {} : { tab: k }, { replace: true })}>
            {texto}
          </button>
        ))}
      </div>
      {tab === 'inventario' && <Inventario />}
      {tab === 'fallas' && <Fallas />}
      {tab === 'mantenimiento' && <Mantenimiento />}
    </>
  )
}

const sinAcentos = (s: string) => s.normalize('NFD').replace(/[̀-ͯ]/g, '').toLowerCase()

function Inventario() {
  const navegar = useNavigate()
  const [params, setParams] = useSearchParams()
  const estado = (params.get('estado') ?? '') as EstadoEquipo | ''
  const [categoria, setCategoria] = useState<CategoriaEquipo | ''>('')
  const [texto, setTexto] = useState('')
  const [creando, setCreando] = useState(false)
  const { datos, error, cargando } = useCarga(() => equipamientoApi.listar(true), [])

  const buscado = sinAcentos(texto.trim())
  const visibles = (datos ?? []).filter(
    (e) =>
      (estado ? e.estado === estado : e.estado !== 'DadaDeBaja') &&
      (!categoria || e.categoria === categoria) &&
      (!buscado || sinAcentos([e.nombre, e.marca, e.modelo, e.numeroSerie].filter(Boolean).join(' ')).includes(buscado)),
  )

  return (
    <>
      <div className="filtros">
        <div className="buscador">
          <Search size={18} aria-hidden />
          <input type="search" placeholder="Buscar por nombre, marca o número de serie…" value={texto} onChange={(e) => setTexto(e.target.value)} aria-label="Buscar" />
        </div>
        <select value={estado} onChange={(e) => setParams(e.target.value ? { estado: e.target.value } : {}, { replace: true })} aria-label="Estado">
          <option value="">En uso</option>
          {(['Operativa', 'ConFalla', 'FueraDeServicio', 'DadaDeBaja'] as const).map((e) => (
            <option key={e} value={e}>
              {textoEstadoEquipo[e]}
            </option>
          ))}
        </select>
        <select value={categoria} onChange={(e) => setCategoria(e.target.value as CategoriaEquipo | '')} aria-label="Categoría">
          <option value="">Todas las categorías</option>
          {categoriasEquipo.map((c) => (
            <option key={c} value={c}>
              {textoCategoria[c]}
            </option>
          ))}
        </select>
        <button className="btn btn-primario" onClick={() => setCreando(true)}>
          <Plus size={18} /> Nuevo equipo
        </button>
      </div>

      <Alerta>{error}</Alerta>
      {cargando && !datos && <Cargando />}
      {datos && visibles.length === 0 && <Vacio>{datos.length === 0 ? 'Todavía no cargaste ningún equipo.' : 'No hay equipos con esos filtros.'}</Vacio>}
      {visibles.length > 0 && (
        <div className="tabla-contenedor">
          <table className="tabla tabla-clic">
            <thead>
              <tr>
                <th>Equipo</th>
                <th className="ocultar-movil">Categoría</th>
                <th>Estado</th>
                <th className="ocultar-movil">Último mantenimiento</th>
                <th className="ocultar-movil">Próximo</th>
              </tr>
            </thead>
            <tbody>
              {visibles.map((e) => (
                <tr key={e.id} onClick={() => navegar(`/admin/equipamiento/${e.id}`)}>
                  <td>
                    <Link to={`/admin/equipamiento/${e.id}`} onClick={(ev) => ev.stopPropagation()}>
                      {e.nombre}
                    </Link>
                    {e.cantidad > 1 && <span className="texto-suave"> × {e.cantidad}</span>}
                    <div className="texto-suave texto-chico">{marcaModelo(e)}</div>
                  </td>
                  <td className="ocultar-movil">{textoCategoria[e.categoria]}</td>
                  <td>
                    <Badge tono={tonoEstadoEquipo[e.estado]}>{textoEstadoEquipo[e.estado]}</Badge>
                  </td>
                  <td className="ocultar-movil">{fecha(e.ultimoMantenimiento)}</td>
                  <td className="ocultar-movil">{fecha(e.proximoMantenimiento)}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
      {creando && (
        <EquipoModal
          equipo={null}
          onCerrar={() => setCreando(false)}
          onListo={(id, aviso) => navegar(`/admin/equipamiento/${id}`, { state: { aviso } })}
        />
      )}
    </>
  )
}

function Fallas() {
  const [abiertas, setAbiertas] = useState(true)
  const { datos, error, cargando, recargar } = useCarga(() => equipamientoApi.fallas(abiertas), [abiertas])

  return (
    <>
      <div className="filtros">
        <select value={abiertas ? '1' : '0'} onChange={(e) => setAbiertas(e.target.value === '1')} aria-label="Estado">
          <option value="1">Abiertas</option>
          <option value="0">Resueltas</option>
        </select>
        <p className="texto-suave filtros-texto">Para reportar una falla, entrá a la ficha del equipo.</p>
      </div>
      <Alerta>{error}</Alerta>
      {cargando && <Cargando />}
      {!cargando && datos && (datos.length === 0 ? <Vacio>{abiertas ? 'No hay fallas abiertas. 👏' : 'Todavía no se resolvió ninguna falla.'}</Vacio> : <ListaFallas fallas={datos} onCambio={recargar} conEquipo />)}
    </>
  )
}

/** Fallas con sus acciones (pasar a reparación, resolver). La usan esta pantalla y la ficha del equipo. */
export function ListaFallas({ fallas, onCambio, conEquipo = false, soloLectura = false }: { fallas: Falla[]; onCambio: () => void; conEquipo?: boolean; soloLectura?: boolean }) {
  const [modal, setModal] = useState<{ tipo: 'reparar' | 'resolver'; falla: Falla } | null>(null)
  const [errorFoto, setErrorFoto] = useState<string | null>(null)

  function listo() {
    setModal(null)
    onCambio()
  }

  return (
    <>
      <Alerta>{errorFoto}</Alerta>
      <ul className="lista-fallas">
        {fallas.map((f) => (
          <li key={f.id} className={conEquipo ? 'tarjeta' : ''}>
            <div className="falla-texto">
              {conEquipo && (
                <Link to={`/admin/equipamiento/${f.equipoId}`} className="falla-equipo">
                  {f.equipo}
                </Link>
              )}
              <div className="fila-badges">
                <Badge tono={tonoEstadoFalla[f.estado]}>{textoEstadoFalla[f.estado]}</Badge>
                {f.estado !== 'Resuelta' && <Badge tono={f.gravedad === 'Grave' ? 'error' : 'neutro'}>{textoGravedad[f.gravedad]}</Badge>}
              </div>
              <p>{f.descripcion}</p>
              <p className="texto-suave texto-chico">
                {fechaHora(f.fechaReporte)}
                {f.reportadoPor && ` · ${f.reportadoPor}`}
              </p>
              {f.estado === 'EnReparacion' && (
                <p className="texto-suave texto-chico">
                  En reparación desde el {fecha(f.fechaReparacion)}
                  {f.tecnico && ` · ${f.tecnico}`}
                </p>
              )}
              {f.estado === 'Resuelta' && (
                <p className="texto-chico">
                  <strong>{fecha(f.fechaResolucion)}:</strong> {f.trabajo}
                  <span className="texto-suave">
                    {f.tecnico && ` · ${f.tecnico}`}
                    {f.costo !== null && ` · ${pesos(f.costo)}${f.enGastos ? ' (en Gastos)' : ''}`}
                  </span>
                </p>
              )}
            </div>
            <div className="acciones">
              {f.tieneFoto && (
                <button className="btn btn-chico" onClick={() => abrirArchivoPrivado(equipamientoApi.rutaFotoFalla(f.id)).catch((e: Error) => setErrorFoto(e.message))}>
                  <ImageIcon size={15} /> Foto
                </button>
              )}
              {!soloLectura && f.estado === 'Reportada' && (
                <button className="btn btn-chico" onClick={() => setModal({ tipo: 'reparar', falla: f })}>
                  <Wrench size={15} /> Pasar a reparación
                </button>
              )}
              {!soloLectura && f.estado !== 'Resuelta' && (
                <button className="btn btn-chico btn-primario" onClick={() => setModal({ tipo: 'resolver', falla: f })}>
                  <Check size={15} /> Resolver
                </button>
              )}
            </div>
          </li>
        ))}
      </ul>
      {modal?.tipo === 'reparar' && <RepararModal falla={modal.falla} onCerrar={() => setModal(null)} onListo={listo} />}
      {modal?.tipo === 'resolver' && <ResolverFallaModal falla={modal.falla} onCerrar={() => setModal(null)} onListo={listo} />}
    </>
  )
}

function Mantenimiento() {
  const { datos, error, cargando, recargar } = useCarga(() => equipamientoApi.tareas(), [])
  const [haciendo, setHaciendo] = useState<TareaMantenimiento | null>(null)

  return (
    <>
      <p className="texto-suave">Las tareas se cargan en la ficha de cada equipo. Al marcar una como hecha, se calcula la próxima fecha.</p>
      <Alerta>{error}</Alerta>
      {cargando && !datos && <Cargando />}
      {datos && datos.length === 0 && <Vacio>Todavía no hay tareas de mantenimiento cargadas.</Vacio>}
      {datos && datos.length > 0 && (
        <div className="tabla-contenedor">
          <table className="tabla">
            <thead>
              <tr>
                <th>Tarea</th>
                <th className="ocultar-movil">Cada</th>
                <th className="ocultar-movil">Última vez</th>
                <th>Próxima</th>
                <th />
              </tr>
            </thead>
            <tbody>
              {datos.map((t) => {
                const v = vencimientoTarea(t.diasRestantes)
                return (
                  <tr key={t.id}>
                    <td>
                      <strong>{t.nombre}</strong>
                      <div className="texto-chico">
                        <Link to={`/admin/equipamiento/${t.equipoId}`}>{t.equipo}</Link>
                      </div>
                    </td>
                    <td className="ocultar-movil">{t.cadaDias} días</td>
                    <td className="ocultar-movil">{fecha(t.ultima)}</td>
                    <td>
                      <div className="sin-salto">{fecha(t.proxima)}</div>
                      <Badge tono={v.tono}>{v.texto}</Badge>
                    </td>
                    <td className="acciones-fila">
                      <button className="btn btn-chico btn-primario" onClick={() => setHaciendo(t)}>
                        <Check size={15} /> Hecho
                      </button>
                    </td>
                  </tr>
                )
              })}
            </tbody>
          </table>
        </div>
      )}
      {haciendo && (
        <RealizadoModal
          tarea={haciendo}
          onCerrar={() => setHaciendo(null)}
          onListo={() => {
            setHaciendo(null)
            recargar()
          }}
        />
      )}
    </>
  )
}
