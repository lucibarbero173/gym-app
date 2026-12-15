import { useState, type FormEvent } from 'react'
import { useSearchParams } from 'react-router'
import { actividadesApi } from '../../api/actividades'
import { planesApi } from '../../api/planes'
import type { Plan } from '../../api/tipos'
import { Plus } from 'lucide-react'
import { useVersion } from '../../auth/useAuth'
import { Alerta, Badge, Campo, Cargando, Modal, PageHeader, Vacio } from '../../components/ui'
import { sumaPartes, type ParteEdit } from '../../utils/actividades'
import { pesos } from '../../utils/formato'
import { mensajeError, useCarga } from '../../utils/useCarga'
import { Actividades } from './Actividades'
import { ActividadesDelPlan } from './ActividadesDelPlan'

export function Planes() {
  const { conActividades } = useVersion()
  const [params, setParams] = useSearchParams()
  const enActividades = conActividades && params.get('ver') === 'actividades'
  if (!conActividades) return <ListaPlanes />
  return (
    <>
      <PageHeader titulo="Planes" subtitulo="Las actividades del gimnasio y los planes que se arman con ellas" />
      <div className="pestanias" role="tablist">
        <button role="tab" aria-selected={!enActividades} className={!enActividades ? 'activa' : ''} onClick={() => setParams({}, { replace: true })}>
          Planes
        </button>
        <button role="tab" aria-selected={enActividades} className={enActividades ? 'activa' : ''} onClick={() => setParams({ ver: 'actividades' }, { replace: true })}>
          Actividades
        </button>
      </div>
      {enActividades ? <Actividades /> : <ListaPlanes conActividades />}
    </>
  )
}

function ListaPlanes({ conActividades = false }: { conActividades?: boolean }) {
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

  const nuevo = (
    <button className="btn btn-primario" onClick={() => setEditando('nuevo')}>
      <Plus size={18} /> Nuevo plan
    </button>
  )

  return (
    <>
      {conActividades ? (
        <div className="fila-entre barra-lista">
          <p className="texto-suave">Individuales o combinados, con una sola cuota.</p>
          {nuevo}
        </div>
      ) : (
        <PageHeader titulo="Planes" subtitulo="Precios, duración y cantidad de accesos de cada plan" acciones={nuevo} />
      )}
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
                  <td>
                    {p.nombre}
                    {conActividades &&
                      (p.actividades.length === 0 ? (
                        <div>
                          <Badge tono="aviso">Falta la actividad</Badge>
                        </div>
                      ) : (
                        <div className="texto-suave texto-chico">
                          {p.actividades.length === 1 ? p.actividades[0].nombre : p.actividades.map((a) => `${a.nombre} ${pesos(a.importe)}`).join(' + ')}
                        </div>
                      ))}
                  </td>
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
          conActividades={conActividades}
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

function PlanModal({ plan, conActividades, onCerrar, onListo }: { plan: Plan | null; conActividades: boolean; onCerrar: () => void; onListo: () => void }) {
  const [nombre, setNombre] = useState(plan?.nombre ?? '')
  const [precio, setPrecio] = useState(plan ? String(plan.precio) : '')
  const actividades = useCarga(() => (conActividades ? actividadesApi.listar(true) : Promise.resolve([])), [conActividades])
  const [partes, setPartes] = useState<ParteEdit[]>(() =>
    plan?.actividades.length
      ? plan.actividades.map((a) => ({ actividadId: a.actividadId, importe: String(a.importe) }))
      : [{ actividadId: '', importe: plan ? String(plan.precio) : '' }],
  )
  const [combinado, setCombinado] = useState((plan?.actividades.length ?? 0) > 1)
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
      precio: conActividades ? sumaPartes(partes) : Number(precio),
      actividades: conActividades ? partes.map((p) => ({ actividadId: Number(p.actividadId), importe: Number(p.importe) })) : [],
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
        {!conActividades ? (
          <Campo label="Precio *">
            <input type="number" required min={0} step="0.01" value={precio} onChange={(e) => setPrecio(e.target.value)} />
          </Campo>
        ) : actividades.datos?.length === 0 ? (
          <Alerta tipo="aviso">Primero creá las actividades del gimnasio, en la pestaña Actividades.</Alerta>
        ) : (
          <ActividadesDelPlan
            actividades={actividades.datos ?? []}
            partes={partes}
            combinado={combinado}
            onCambio={(p, c) => {
              setPartes(p)
              setCombinado(c)
            }}
          />
        )}
        <Alerta>{actividades.error}</Alerta>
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
          <button className="btn btn-primario" disabled={guardando || (conActividades && !actividades.datos?.length)}>
            {guardando ? 'Guardando…' : 'Guardar'}
          </button>
        </div>
      </form>
    </Modal>
  )
}
