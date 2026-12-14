import { Plus, Trash2 } from 'lucide-react'
import type { DiaSemana, FranjaHorario, Horario } from '../api/tipos'
import { diaDeHoy, diasSemana, hora, textoDia } from '../utils/formato'
import { Vacio } from './ui'

/** Editor de las franjas semanales de un profesor. */
export function EditorHorarios({ horarios, onChange }: { horarios: Horario[]; onChange: (h: Horario[]) => void }) {
  function cambiar(i: number, cambio: Partial<Horario>) {
    onChange(horarios.map((h, j) => (j === i ? { ...h, ...cambio } : h)))
  }
  function agregar() {
    const ultimo = horarios.at(-1)
    onChange([...horarios, { dia: ultimo?.dia ?? 'Lunes', desde: ultimo?.desde ?? '08:00:00', hasta: ultimo?.hasta ?? '12:00:00', actividad: ultimo?.actividad ?? null }])
  }

  return (
    <div className="editor-horarios">
      {horarios.length === 0 && <p className="texto-suave">Sin franjas cargadas.</p>}
      {horarios.map((h, i) => (
        <div key={i} className="fila-horario">
          <select aria-label="Día" value={h.dia} onChange={(e) => cambiar(i, { dia: e.target.value as DiaSemana })}>
            {diasSemana.map((d) => (
              <option key={d} value={d}>
                {textoDia[d]}
              </option>
            ))}
          </select>
          <input aria-label="Desde" type="time" value={hora(h.desde)} onChange={(e) => cambiar(i, { desde: `${e.target.value}:00` })} required />
          <input aria-label="Hasta" type="time" value={hora(h.hasta)} onChange={(e) => cambiar(i, { hasta: `${e.target.value}:00` })} required />
          <input aria-label="Actividad" placeholder="Actividad (opcional)" value={h.actividad ?? ''} maxLength={100} onChange={(e) => cambiar(i, { actividad: e.target.value || null })} />
          <button type="button" className="btn-icono" aria-label="Quitar franja" onClick={() => onChange(horarios.filter((_, j) => j !== i))}>
            <Trash2 size={18} />
          </button>
        </div>
      ))}
      <button type="button" className="btn btn-chico" onClick={agregar}>
        <Plus size={16} /> Agregar franja
      </button>
    </div>
  )
}

/** Semana con las franjas de cada profesor; el día de hoy resaltado. */
export function GrillaHorarios({ franjas, mostrarProfesor = true }: { franjas: FranjaHorario[]; mostrarProfesor?: boolean }) {
  if (franjas.length === 0) return <Vacio>No hay horarios cargados.</Vacio>
  const hoy = diaDeHoy()
  return (
    <div className="grilla-semana">
      {diasSemana.map((d) => {
        const delDia = franjas.filter((f) => f.dia === d).sort((a, b) => a.desde.localeCompare(b.desde))
        return (
          <section key={d} className={`semana-dia ${d === hoy ? 'hoy' : ''}`} aria-label={textoDia[d]}>
            <h4>
              {textoDia[d]}
              {d === hoy && <span className="badge badge-info">Hoy</span>}
            </h4>
            {delDia.length === 0 && <span className="texto-suave">—</span>}
            {delDia.map((f, i) => (
              <div key={i} className="franja">
                <strong>
                  {hora(f.desde)}–{hora(f.hasta)}
                </strong>
                {mostrarProfesor && <span>{f.profesor}</span>}
                {f.actividad && <span className="texto-suave">{f.actividad}</span>}
              </div>
            ))}
          </section>
        )
      })}
    </div>
  )
}
