import { Ban, FileText, Paperclip, Pencil, Plus, Repeat, Search } from 'lucide-react'
import { useEffect, useState, type FormEvent } from 'react'
import { useSearchParams } from 'react-router'
import { gastosApi } from '../../api/negocio'
import type { CategoriaGasto, Gasto } from '../../api/tipos'
import { Alerta, Badge, Cargando, PageHeader, Tarjeta, Vacio } from '../../components/ui'
import { abrirArchivoPrivado } from '../../utils/archivoPrivado'
import { fecha, hoyISO, pesos, textoMedio } from '../../utils/formato'
import { useCarga } from '../../utils/useCarga'
import { useEnvio } from '../../utils/useEnvio'
import { AnularGastoModal, GastoModal, GastosFijosModal } from './GastoModales'

const mesActual = () => hoyISO().slice(0, 7)

function rangoMes(mes: string): { desde: string; hasta: string; anio: number; numero: number } {
  const [anio, numero] = mes.split('-').map(Number)
  const ultimo = new Date(anio, numero, 0).getDate()
  return { desde: `${mes}-01`, hasta: `${mes}-${String(ultimo).padStart(2, '0')}`, anio, numero }
}

const nombreDelMes = (mes: string) => {
  const [a, m] = mes.split('-').map(Number)
  return new Date(a, m - 1, 1).toLocaleDateString('es-AR', { month: 'long', year: 'numeric' })
}

export function Gastos() {
  const [params, setParams] = useSearchParams()
  const pestania = params.get('tab') === 'categorias' ? 'categorias' : 'gastos'

  return (
    <>
      <PageHeader titulo="Gastos" subtitulo="Lo que gasta el gimnasio, para calcular la rentabilidad" />
      <div className="pestanias" role="tablist">
        <button role="tab" aria-selected={pestania === 'gastos'} className={pestania === 'gastos' ? 'activa' : ''} onClick={() => setParams({}, { replace: true })}>
          Gastos
        </button>
        <button
          role="tab"
          aria-selected={pestania === 'categorias'}
          className={pestania === 'categorias' ? 'activa' : ''}
          onClick={() => setParams({ tab: 'categorias' }, { replace: true })}
        >
          Categorías
        </button>
      </div>
      {pestania === 'gastos' ? <ListaGastos /> : <Categorias />}
    </>
  )
}

type ModalGasto = { tipo: 'editar'; gasto: Gasto | null } | { tipo: 'anular'; gasto: Gasto } | { tipo: 'fijos' } | null

function ListaGastos() {
  const [params, setParams] = useSearchParams()
  const mes = params.get('mes') || mesActual()
  const categoriaId = params.get('categoria') ?? ''
  const texto = params.get('q') ?? ''
  const conAnulados = params.get('anulados') === '1'
  const [busqueda, setBusqueda] = useState(texto)
  const [modal, setModal] = useState<ModalGasto>(null)
  const { desde, hasta, anio, numero } = rangoMes(mes)

  function actualizar(cambios: Record<string, string>) {
    const nuevo = new URLSearchParams(params)
    for (const [k, v] of Object.entries(cambios)) {
      if (v) nuevo.set(k, v)
      else nuevo.delete(k)
    }
    setParams(nuevo, { replace: true })
  }

  useEffect(() => {
    const t = setTimeout(() => {
      if (busqueda !== texto) actualizar({ q: busqueda })
    }, 350)
    return () => clearTimeout(t)
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [busqueda])

  const categorias = useCarga(() => gastosApi.categorias(), [])
  const listado = useCarga(
    () => gastosApi.listar({ desde, hasta, categoriaId: categoriaId ? Number(categoriaId) : undefined, texto: texto || undefined, incluirAnulados: conAnulados }),
    [desde, hasta, categoriaId, texto, conAnulados],
  )
  const fijos = useCarga(() => gastosApi.fijosPendientes(anio, numero), [anio, numero])

  const recargar = () => {
    setModal(null)
    listado.recargar()
    fijos.recargar()
  }

  const datos = listado.datos
  const pendientes = fijos.datos ?? []

  return (
    <>
      <div className="filtros">
        <label className="filtro-fecha">
          Mes
          <input type="month" value={mes} max={mesActual()} onChange={(e) => actualizar({ mes: e.target.value === mesActual() ? '' : e.target.value })} />
        </label>
        <select value={categoriaId} onChange={(e) => actualizar({ categoria: e.target.value })} aria-label="Categoría">
          <option value="">Todas las categorías</option>
          {categorias.datos?.map((c) => (
            <option key={c.id} value={c.id}>
              {c.nombre}
              {c.activa ? '' : ' (desactivada)'}
            </option>
          ))}
        </select>
        <div className="buscador">
          <Search size={18} aria-hidden />
          <input type="search" placeholder="Buscar por descripción o proveedor…" value={busqueda} onChange={(e) => setBusqueda(e.target.value)} aria-label="Buscar" />
        </div>
        <label>
          <input type="checkbox" checked={conAnulados} onChange={(e) => actualizar({ anulados: e.target.checked ? '1' : '' })} />
          Ver anulados
        </label>
        <button className="btn btn-primario" onClick={() => setModal({ tipo: 'editar', gasto: null })} disabled={!categorias.datos}>
          <Plus size={18} /> Nuevo gasto
        </button>
      </div>

      {pendientes.length > 0 && (
        <div className="aviso-fijos">
          <Repeat size={20} aria-hidden />
          <div>
            <strong>
              {pendientes.length === 1 ? 'Falta cargar 1 gasto fijo' : `Faltan cargar ${pendientes.length} gastos fijos`} de {nombreDelMes(mes)}
            </strong>
            <p className="texto-suave">{pendientes.map((p) => p.descripcion).join(' · ')}</p>
          </div>
          <button className="btn btn-primario" onClick={() => setModal({ tipo: 'fijos' })}>
            Revisar y cargar
          </button>
        </div>
      )}

      <Alerta>{listado.error ?? categorias.error}</Alerta>
      {listado.cargando && !datos && <Cargando />}
      {datos && (
        <>
          <div className="resumen-gastos">
            <div>
              <span className="texto-suave">Total de {nombreDelMes(mes)}</span>
              <strong className="total-gastos">{pesos(datos.total)}</strong>
            </div>
            {datos.porCategoria.length > 0 && (
              <ul className="chips-categorias" aria-label="Total por categoría">
                {datos.porCategoria.map((c) => (
                  <li key={c.categoriaId}>
                    <button className={`chip ${String(c.categoriaId) === categoriaId ? 'on' : ''}`} onClick={() => actualizar({ categoria: String(c.categoriaId) === categoriaId ? '' : String(c.categoriaId) })}>
                      {c.categoria} · {pesos(c.total)}
                    </button>
                  </li>
                ))}
              </ul>
            )}
          </div>
          {datos.items.length === 0 ? (
            <Vacio>{texto || categoriaId ? 'No hay gastos con esos filtros.' : `Todavía no hay gastos cargados en ${nombreDelMes(mes)}.`}</Vacio>
          ) : (
            <div className="tabla-contenedor">
              <table className="tabla">
                <thead>
                  <tr>
                    <th>Fecha</th>
                    <th>Categoría</th>
                    <th>Descripción</th>
                    <th className="ocultar-movil">Medio</th>
                    <th className="numero">Importe</th>
                    <th />
                  </tr>
                </thead>
                <tbody>
                  {datos.items.map((g) => (
                    <tr key={g.id} className={g.estado === 'Anulado' ? 'fila-inactiva' : undefined}>
                      <td className="sin-salto">{fecha(g.fecha)}</td>
                      <td>{g.categoria}</td>
                      <td>
                        {g.descripcion}
                        {g.esFijo && (
                          <>
                            {' '}
                            <Badge tono="info">Fijo</Badge>
                          </>
                        )}
                        {g.estado === 'Anulado' && (
                          <>
                            {' '}
                            <Badge tono="error">Anulado</Badge>
                          </>
                        )}
                        {(g.proveedor || g.motivoAnulacion) && (
                          <div className="texto-suave texto-chico">{g.estado === 'Anulado' ? `Motivo: ${g.motivoAnulacion}` : g.proveedor}</div>
                        )}
                      </td>
                      <td className="ocultar-movil">{textoMedio[g.medioPago]}</td>
                      <td className="numero sin-salto">{pesos(g.importe)}</td>
                      <td className="acciones">
                        {g.tieneComprobante && (
                          <button className="btn-icono" title="Ver comprobante" aria-label="Ver comprobante" onClick={() => abrirArchivoPrivado(gastosApi.rutaComprobante(g.id))}>
                            {g.comprobanteEsPdf ? <FileText size={17} /> : <Paperclip size={17} />}
                          </button>
                        )}
                        {g.estado === 'Registrado' && (
                          <>
                            <button className="btn-icono" title="Editar" aria-label="Editar" onClick={() => setModal({ tipo: 'editar', gasto: g })}>
                              <Pencil size={17} />
                            </button>
                            <button className="btn-icono" title="Anular" aria-label="Anular" onClick={() => setModal({ tipo: 'anular', gasto: g })}>
                              <Ban size={17} />
                            </button>
                          </>
                        )}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </>
      )}

      {modal?.tipo === 'editar' && categorias.datos && (
        <GastoModal gasto={modal.gasto} categorias={categorias.datos} onCerrar={() => setModal(null)} onListo={recargar} />
      )}
      {modal?.tipo === 'anular' && <AnularGastoModal gasto={modal.gasto} onCerrar={() => setModal(null)} onListo={recargar} />}
      {modal?.tipo === 'fijos' && (
        <GastosFijosModal anio={anio} mes={numero} propuestos={pendientes} onCerrar={() => setModal(null)} onListo={recargar} />
      )}
    </>
  )
}

function Categorias() {
  const { datos, error, cargando, recargar } = useCarga(() => gastosApi.categorias(), [])
  const [nombre, setNombre] = useState('')
  const [editando, setEditando] = useState<{ id: number; nombre: string } | null>(null)
  const envio = useEnvio()

  function crear(e: FormEvent) {
    e.preventDefault()
    envio.ejecutar(async () => {
      await gastosApi.crearCategoria(nombre)
      setNombre('')
      recargar()
    })
  }

  const guardar = (c: CategoriaGasto, cambios: { nombre?: string; activa?: boolean }) =>
    envio.ejecutar(async () => {
      await gastosApi.editarCategoria(c.id, cambios.nombre ?? c.nombre, cambios.activa ?? c.activa)
      setEditando(null)
      recargar()
    })

  return (
    <Tarjeta titulo="Categorías de gasto" subtitulo="Las desactivadas no se ofrecen para gastos nuevos; los gastos viejos las conservan.">
      <Alerta>{error ?? envio.error}</Alerta>
      <form className="fila-form" onSubmit={crear}>
        <input placeholder="Nueva categoría" maxLength={60} value={nombre} onChange={(e) => setNombre(e.target.value)} aria-label="Nombre de la nueva categoría" />
        <button className="btn btn-primario" disabled={!nombre.trim() || envio.enviando}>
          <Plus size={16} /> Agregar
        </button>
      </form>
      {cargando && !datos && <Cargando />}
      {datos && (
        <ul className="lista-categorias">
          {datos.map((c) => (
            <li key={c.id} className={c.activa ? '' : 'fila-inactiva'}>
              {editando?.id === c.id ? (
                <form
                  className="fila-form"
                  onSubmit={(e) => {
                    e.preventDefault()
                    guardar(c, { nombre: editando.nombre })
                  }}
                >
                  <input autoFocus maxLength={60} value={editando.nombre} onChange={(e) => setEditando({ id: c.id, nombre: e.target.value })} aria-label="Nombre" />
                  <button className="btn btn-chico btn-primario" disabled={!editando.nombre.trim()}>
                    Guardar
                  </button>
                  <button type="button" className="btn btn-chico" onClick={() => setEditando(null)}>
                    Cancelar
                  </button>
                </form>
              ) : (
                <>
                  <span>
                    <strong>{c.nombre}</strong>
                    <span className="texto-suave texto-chico">
                      {' '}
                      · {c.cantidadGastos === 1 ? '1 gasto' : `${c.cantidadGastos} gastos`}
                    </span>
                  </span>
                  <span className="acciones-categoria">
                    <button className="btn-icono" aria-label={`Renombrar ${c.nombre}`} title="Renombrar" onClick={() => setEditando({ id: c.id, nombre: c.nombre })}>
                      <Pencil size={16} />
                    </button>
                    <button className={`switch ${c.activa ? 'on' : ''}`} role="switch" aria-checked={c.activa} aria-label={c.activa ? `Desactivar ${c.nombre}` : `Activar ${c.nombre}`} onClick={() => guardar(c, { activa: !c.activa })} />
                  </span>
                </>
              )}
            </li>
          ))}
        </ul>
      )}
    </Tarjeta>
  )
}
