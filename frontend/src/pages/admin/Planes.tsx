import { useState, type FormEvent } from 'react'
import { planesApi } from '../../api/planes'
import type { Plan } from '../../api/tipos'
import { Plus } from 'lucide-react'
import { Alerta, Badge, Campo, Cargando, Modal, PageHeader, Vacio } from '../../components/ui'
import { pesos } from '../../utils/formato'
import { mensajeError, useCarga } from '../../utils/useCarga'

export function Planes() {
  const { datos, error, cargando, recargar } = useCarga(() => planesApi.listar(true), [])
  const [editando, setEditando] = useState<Plan | 'nuevo' | null>(null)
  const [aviso, setAviso] = useState<string | null>(null)

  async function cambiarActivo(p: Plan) {
    setAviso(null)
    try {
      await planesApi.cambiarActivo(p.id, !p.activo)
      recargar()
    } catch (e) {
      setAviso(mensajeError(e))
    }
  }

  return (
    <>
      <PageHeader
        titulo="Planes"
        subtitulo="Precios, duración y cantidad de accesos de cada plan"
        acciones={
          <button className="btn btn-primario" onClick={() => setEditando('nuevo')}>
            <Plus size={18} /> Nuevo plan
          </button>
        }
      />
      <Alerta>{error ?? aviso}</Alerta>
      {cargando && !datos && <Cargando />}
      {datos && datos.length === 0 && <Vacio>Todavía no hay planes. Creá el primero.</Vacio>}
      {datos && datos.length > 0 && (
        <div className="tabla-contenedor">
          <table className="tabla">
            <thead>
              <tr>
                <th>Plan</th>
                <th>Precio</th>
                <th>Duración</th>
                <th>Accesos</th>
                <th>Estado</th>
                <th></th>
              </tr>
            </thead>
            <tbody>
              {datos.map((p) => (
                <tr key={p.id} className={p.activo ? '' : 'fila-inactiva'}>
                  <td>{p.nombre}</td>
                  <td>{pesos(p.precio)}</td>
                  <td>{p.duracionDias} días</td>
                  <td>{p.cantidadAccesos ?? 'Ilimitado'}</td>
                  <td>{p.activo ? <Badge tono="ok">Activo</Badge> : <Badge tono="neutro">Desactivado</Badge>}</td>
                  <td className="acciones">
                    <button className="btn btn-chico" onClick={() => setEditando(p)}>
                      Editar
                    </button>
                    <button className="btn btn-chico" onClick={() => cambiarActivo(p)}>
                      {p.activo ? 'Desactivar' : 'Activar'}
                    </button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
      <p className="texto-suave">
        Cambiar el precio de un plan no modifica las membresías ya asignadas. Un plan desactivado no se puede asignar a nuevos socios.
      </p>
      {editando && (
        <PlanModal
          plan={editando === 'nuevo' ? null : editando}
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

function PlanModal({ plan, onCerrar, onListo }: { plan: Plan | null; onCerrar: () => void; onListo: () => void }) {
  const [nombre, setNombre] = useState(plan?.nombre ?? '')
  const [precio, setPrecio] = useState(plan ? String(plan.precio) : '')
  const [duracion, setDuracion] = useState(plan ? String(plan.duracionDias) : '30')
  const [accesos, setAccesos] = useState(plan?.cantidadAccesos ? String(plan.cantidadAccesos) : '')
  const [error, setError] = useState<string | null>(null)
  const [guardando, setGuardando] = useState(false)

  async function guardar(e: FormEvent) {
    e.preventDefault()
    setError(null)
    setGuardando(true)
    const datos = {
      nombre,
      precio: Number(precio),
      duracionDias: Number(duracion),
      cantidadAccesos: accesos ? Number(accesos) : null,
    }
    try {
      if (plan) await planesApi.editar(plan.id, datos)
      else await planesApi.crear(datos)
      onListo()
    } catch (err) {
      setError(mensajeError(err))
    } finally {
      setGuardando(false)
    }
  }

  return (
    <Modal titulo={plan ? 'Editar plan' : 'Nuevo plan'} onCerrar={onCerrar}>
      <form onSubmit={guardar}>
        <Alerta>{error}</Alerta>
        <Campo label="Nombre *">
          <input required maxLength={100} value={nombre} onChange={(e) => setNombre(e.target.value)} />
        </Campo>
        <Campo label="Precio *">
          <input type="number" required min={0} step="0.01" value={precio} onChange={(e) => setPrecio(e.target.value)} />
        </Campo>
        <Campo label="Duración (días) *">
          <input type="number" required min={1} max={3650} value={duracion} onChange={(e) => setDuracion(e.target.value)} />
        </Campo>
        <Campo label="Cantidad de accesos" ayuda="Dejalo vacío si es ilimitado.">
          <input type="number" min={1} value={accesos} onChange={(e) => setAccesos(e.target.value)} />
        </Campo>
        <div className="acciones-form">
          <button type="button" className="btn" onClick={onCerrar}>
            Cancelar
          </button>
          <button className="btn btn-primario" disabled={guardando}>
            {guardando ? 'Guardando…' : 'Guardar'}
          </button>
        </div>
      </form>
    </Modal>
  )
}
