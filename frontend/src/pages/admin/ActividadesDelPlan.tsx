import { Plus, Trash2 } from 'lucide-react'
import type { Actividad } from '../../api/tipos'
import { Campo } from '../../components/ui'
import { sumaPartes, type ParteEdit } from '../../utils/actividades'
import { pesos } from '../../utils/formato'

/** Parte del formulario de un plan: una actividad con su precio, o varias que suman la cuota. */
export function ActividadesDelPlan({
  actividades,
  partes,
  combinado,
  onCambio,
}: {
  actividades: Actividad[]
  partes: ParteEdit[]
  combinado: boolean
  onCambio: (partes: ParteEdit[], combinado: boolean) => void
}) {
  const cambiar = (i: number, cambio: Partial<ParteEdit>) => onCambio(partes.map((p, j) => (j === i ? { ...p, ...cambio } : p)), combinado)
  const elegir = (aCombinado: boolean) => {
    if (aCombinado === combinado) return
    onCambio(aCombinado ? [...partes, { actividadId: '', importe: '' }] : partes.slice(0, 1), aCombinado)
  }
  // Las ya elegidas en otra fila no se ofrecen; la propia sí, aunque esté desactivada.
  const opciones = (i: number) => actividades.filter((a) => (a.activa || a.id === partes[i].actividadId) && !partes.some((p, j) => j !== i && p.actividadId === a.id))

  return (
    <>
      <fieldset className="opciones-gravedad">
        <legend className="campo-label">Tipo de plan</legend>
        <label className={combinado ? '' : 'elegida'}>
          <input type="radio" name="tipo-plan" checked={!combinado} onChange={() => elegir(false)} />
          Individual
        </label>
        <label className={combinado ? 'elegida' : ''}>
          <input type="radio" name="tipo-plan" checked={combinado} onChange={() => elegir(true)} />
          Combinado
        </label>
      </fieldset>
      {partes.map((p, i) => (
        <div key={i} className="parte-actividad">
          <Campo label={combinado ? `Actividad ${i + 1} *` : 'Actividad *'}>
            <select required value={p.actividadId} onChange={(e) => cambiar(i, { actividadId: e.target.value ? Number(e.target.value) : '' })}>
              <option value="">Elegí…</option>
              {opciones(i).map((a) => (
                <option key={a.id} value={a.id}>
                  {a.nombre}
                </option>
              ))}
            </select>
          </Campo>
          <Campo label={combinado ? 'Su parte *' : 'Precio *'}>
            <input type="number" inputMode="decimal" required min={0} step="0.01" value={p.importe} onChange={(e) => cambiar(i, { importe: e.target.value })} />
          </Campo>
          {combinado && partes.length > 2 && (
            <button type="button" className="btn-icono" aria-label={`Quitar la actividad ${i + 1}`} onClick={() => onCambio(partes.filter((_, j) => j !== i), true)}>
              <Trash2 size={18} />
            </button>
          )}
        </div>
      ))}
      {combinado && (
        <div className="fila-entre total-plan">
          <button type="button" className="btn btn-chico" onClick={() => onCambio([...partes, { actividadId: '', importe: '' }], true)}>
            <Plus size={16} /> Otra actividad
          </button>
          <span>
            Cuota final: <strong>{pesos(sumaPartes(partes))}</strong>
          </span>
        </div>
      )}
    </>
  )
}
