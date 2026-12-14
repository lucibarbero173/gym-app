import { Archive, ArchiveRestore, Pencil, PlayCircle, Plus, Search } from 'lucide-react'
import { useState } from 'react'
import { ejerciciosApi } from '../../api/entrenamiento'
import type { Ejercicio, GrupoMuscular, GuardarEjercicio } from '../../api/tipos'
import { Alerta, Badge, Campo, Cargando, Modal, PageHeader, Vacio } from '../../components/ui'
import { gruposMusculares, textoGrupo } from '../../utils/formato'
import { mensajeError, useCarga } from '../../utils/useCarga'
import { VideoModal } from './VideoModal'

export function Ejercicios() {
  const [busqueda, setBusqueda] = useState('')
  const [grupo, setGrupo] = useState<GrupoMuscular | ''>('')
  const [inactivos, setInactivos] = useState(false)
  const { datos, error, cargando, recargar } = useCarga(
    () => ejerciciosApi.listar({ busqueda: busqueda.trim() || undefined, grupo, incluirInactivos: inactivos }),
    [busqueda.trim(), grupo, inactivos],
  )
  const [editando, setEditando] = useState<Ejercicio | null | 'nuevo'>(null)
  const [video, setVideo] = useState<Ejercicio | null>(null)
  const [aviso, setAviso] = useState<string | null>(null)

  async function cambiarActivo(e: Ejercicio) {
    setAviso(null)
    try {
      await ejerciciosApi.cambiarActivo(e.id, !e.activo)
      recargar()
    } catch (err) {
      setAviso(mensajeError(err))
    }
  }

  return (
    <>
      <PageHeader
        titulo="Ejercicios"
        subtitulo="Biblioteca para armar las rutinas"
        acciones={
          <button className="btn btn-primario" onClick={() => setEditando('nuevo')}>
            <Plus size={18} /> Nuevo ejercicio
          </button>
        }
      />
      <div className="filtros">
        <div className="buscador">
          <Search size={18} />
          <input type="search" placeholder="Buscar ejercicio" value={busqueda} onChange={(e) => setBusqueda(e.target.value)} aria-label="Buscar ejercicio" />
        </div>
        <select value={grupo} onChange={(e) => setGrupo(e.target.value as GrupoMuscular | '')} aria-label="Grupo muscular">
          <option value="">Todos los grupos</option>
          {gruposMusculares.map((g) => (
            <option key={g} value={g}>
              {textoGrupo[g]}
            </option>
          ))}
        </select>
        <label className="check">
          <input type="checkbox" checked={inactivos} onChange={(e) => setInactivos(e.target.checked)} /> Ver dados de baja
        </label>
      </div>
      <Alerta>{error ?? aviso}</Alerta>
      {cargando && !datos && <Cargando />}
      {datos && datos.length === 0 && <Vacio>No hay ejercicios con ese filtro.</Vacio>}
      {datos && datos.length > 0 && (
        <ul className="grilla-ejercicios">
          {datos.map((e) => (
            <li key={e.id} className={`tarjeta ejercicio-card ${e.activo ? '' : 'fila-inactiva'}`}>
              <div className="fila-entre">
                <span className={`grupo grupo-${e.grupoMuscular}`}>{textoGrupo[e.grupoMuscular]}</span>
                {!e.activo && <Badge tono="neutro">De baja</Badge>}
              </div>
              <strong>{e.nombre}</strong>
              {e.descripcion && <p className="texto-suave ejercicio-desc">{e.descripcion}</p>}
              <div className="ejercicio-acciones">
                {e.videoUrl ? (
                  <button className="btn btn-chico" onClick={() => setVideo(e)}>
                    <PlayCircle size={16} /> Video
                  </button>
                ) : (
                  <span className="texto-suave chico">Sin video</span>
                )}
                <span className="acciones">
                  <button className="btn btn-chico" onClick={() => setEditando(e)} aria-label={`Editar ${e.nombre}`} title="Editar">
                    <Pencil size={16} />
                  </button>
                  <button
                    className="btn btn-chico"
                    onClick={() => cambiarActivo(e)}
                    aria-label={`${e.activo ? 'Dar de baja' : 'Reactivar'} ${e.nombre}`}
                    title={e.activo ? 'Dar de baja' : 'Reactivar'}
                  >
                    {e.activo ? <Archive size={16} /> : <ArchiveRestore size={16} />}
                  </button>
                </span>
              </div>
            </li>
          ))}
        </ul>
      )}
      {editando && (
        <EjercicioModal
          ejercicio={editando === 'nuevo' ? null : editando}
          onCerrar={() => setEditando(null)}
          onListo={() => {
            setEditando(null)
            recargar()
          }}
        />
      )}
      {video && <VideoModal titulo={video.nombre} url={video.videoUrl!} onCerrar={() => setVideo(null)} />}
    </>
  )
}

export function EjercicioModal({
  ejercicio,
  crearNuevo = false,
  onCerrar,
  onListo,
}: {
  ejercicio: Ejercicio | null
  /** Usa `ejercicio` solo para precargar los campos y crea uno nuevo. */
  crearNuevo?: boolean
  onCerrar: () => void
  onListo: (e: Ejercicio) => void
}) {
  const editar = ejercicio && !crearNuevo ? ejercicio : null
  const [f, setF] = useState<GuardarEjercicio>({
    nombre: ejercicio?.nombre ?? '',
    grupoMuscular: ejercicio?.grupoMuscular ?? '',
    descripcion: ejercicio?.descripcion ?? '',
    videoUrl: ejercicio?.videoUrl ?? '',
  })
  const [error, setError] = useState<string | null>(null)
  const [enviando, setEnviando] = useState(false)

  async function enviar(e: React.FormEvent) {
    e.preventDefault()
    setError(null)
    setEnviando(true)
    const datos = { ...f, descripcion: f.descripcion?.trim() || null, videoUrl: f.videoUrl?.trim() || null }
    try {
      onListo(editar ? await ejerciciosApi.editar(editar.id, datos) : await ejerciciosApi.crear(datos))
    } catch (err) {
      setError(mensajeError(err))
    } finally {
      setEnviando(false)
    }
  }

  return (
    <Modal titulo={editar ? 'Editar ejercicio' : 'Nuevo ejercicio'} onCerrar={onCerrar}>
      <form onSubmit={enviar}>
        <Campo label="Nombre">
          <input value={f.nombre} onChange={(e) => setF({ ...f, nombre: e.target.value })} required maxLength={120} autoFocus />
        </Campo>
        <Campo label="Grupo muscular">
          <select value={f.grupoMuscular} onChange={(e) => setF({ ...f, grupoMuscular: e.target.value as GrupoMuscular })} required>
            <option value="">Elegí…</option>
            {gruposMusculares.map((g) => (
              <option key={g} value={g}>
                {textoGrupo[g]}
              </option>
            ))}
          </select>
        </Campo>
        <Campo label="Link del video" ayuda="YouTube o cualquier link https. Los de YouTube se ven dentro de la app.">
          <input type="url" value={f.videoUrl ?? ''} onChange={(e) => setF({ ...f, videoUrl: e.target.value })} placeholder="https://www.youtube.com/watch?v=…" maxLength={500} />
        </Campo>
        <Campo label="Descripción / técnica">
          <textarea rows={3} value={f.descripcion ?? ''} onChange={(e) => setF({ ...f, descripcion: e.target.value })} maxLength={1000} />
        </Campo>
        <Alerta>{error}</Alerta>
        <div className="acciones-form">
          <button type="button" className="btn" onClick={onCerrar}>
            Cancelar
          </button>
          <button className="btn btn-primario" disabled={enviando}>
            {enviando ? 'Guardando…' : 'Guardar'}
          </button>
        </div>
      </form>
    </Modal>
  )
}
