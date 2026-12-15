import { Plus } from 'lucide-react'
import { useState, type FormEvent } from 'react'
import { actividadesApi } from '../../api/actividades'
import type { Actividad } from '../../api/tipos'
import { useAuth } from '../../auth/useAuth'
import { Alerta, Badge, Campo, Cargando, Modal, Vacio } from '../../components/ui'
import { mensajeError, useCarga } from '../../utils/useCarga'
import { useEnvio } from '../../utils/useEnvio'

/** Actividades del gimnasio (pestaña de Planes, solo en la versión con actividades). */
export function Actividades() {
  const { refrescar } = useAuth()
  const { datos, error, cargando, recargar } = useCarga(() => actividadesApi.listar(true), [])
  const [editando, setEditando] = useState<Actividad | 'nueva' | null>(null)
  const [aviso, setAviso] = useState<string | null>(null)

  // Según las actividades, el menú muestra o no las rutinas.
  const actualizar = () => {
    recargar()
    refrescar().catch(() => {})
  }

  async function cambiarActiva(a: Actividad) {
    setAviso(null)
    try {
      await actividadesApi.cambiarActiva(a.id, !a.activa)
      actualizar()
    } catch (e) {
      setAviso(mensajeError(e))
    }
  }

  return (
    <>
      <div className="fila-entre barra-lista">
        <p className="texto-suave">Después, cada plan se arma con una actividad o combinando varias.</p>
        <button className="btn btn-primario" onClick={() => setEditando('nueva')}>
          <Plus size={18} /> Nueva actividad
        </button>
      </div>
      <Alerta>{error ?? aviso}</Alerta>
      {cargando && !datos && <Cargando />}
      {datos && datos.length === 0 && <Vacio>Todavía no hay actividades. Creá la primera: por ejemplo, Musculación.</Vacio>}
      {datos && datos.length > 0 && (
        <div className="tabla-contenedor">
          <table className="tabla">
            <thead>
              <tr>
                <th>Actividad</th>
                <th>Rutinas</th>
                <th>Estado</th>
                <th></th>
              </tr>
            </thead>
            <tbody>
              {datos.map((a) => (
                <tr key={a.id} className={a.activa ? '' : 'fila-inactiva'}>
                  <td>{a.nombre}</td>
                  <td>{a.usaRutinas ? 'Con rutina personal' : 'Sin rutina'}</td>
                  <td>{a.activa ? <Badge tono="ok">Activa</Badge> : <Badge tono="neutro">Desactivada</Badge>}</td>
                  <td className="acciones">
                    <button className="btn btn-chico" onClick={() => setEditando(a)}>
                      Editar
                    </button>
                    <button className="btn btn-chico" onClick={() => cambiarActiva(a)}>
                      {a.activa ? 'Desactivar' : 'Activar'}
                    </button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
      {editando && (
        <ActividadModal
          actividad={editando === 'nueva' ? null : editando}
          onCerrar={() => setEditando(null)}
          onListo={() => {
            setEditando(null)
            actualizar()
          }}
        />
      )}
    </>
  )
}

function ActividadModal({ actividad, onCerrar, onListo }: { actividad: Actividad | null; onCerrar: () => void; onListo: () => void }) {
  const [nombre, setNombre] = useState(actividad?.nombre ?? '')
  const [usaRutinas, setUsaRutinas] = useState(actividad?.usaRutinas ?? false)
  const { error, enviando, ejecutar } = useEnvio()

  function guardar(e: FormEvent) {
    e.preventDefault()
    ejecutar(async () => {
      if (actividad) await actividadesApi.editar(actividad.id, { nombre, usaRutinas })
      else await actividadesApi.crear({ nombre, usaRutinas })
      onListo()
    })
  }

  return (
    <Modal titulo={actividad ? 'Editar actividad' : 'Nueva actividad'} onCerrar={onCerrar}>
      <form onSubmit={guardar}>
        <Alerta>{error}</Alerta>
        <Campo label="Nombre *">
          <input required maxLength={60} value={nombre} onChange={(e) => setNombre(e.target.value)} placeholder="Ej.: Boxeo" />
        </Campo>
        <label className="check">
          <input type="checkbox" checked={usaRutinas} onChange={(e) => setUsaRutinas(e.target.checked)} />
          <span>
            Usa rutina personal
            <span className="campo-ayuda">Marcalo en musculación. En clases como spinning o GAP, dejalo sin marcar: el socio no ve la sección Rutina.</span>
          </span>
        </label>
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
