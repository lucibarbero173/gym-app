import { useState } from 'react'
import type { Concurrencia } from '../../api/tipos'
import { Vacio } from '../../components/ui'

const DIAS = ['Lun', 'Mar', 'Mié', 'Jue', 'Vie', 'Sáb', 'Dom']
const DIAS_LARGOS = ['Lunes', 'Martes', 'Miércoles', 'Jueves', 'Viernes', 'Sábado', 'Domingo']
/** Escalones de la escala secuencial (un solo tono, de claro a oscuro). */
const ESCALONES = [0, 20, 40, 60, 80, 100]

const fmt = (n: number) => n.toLocaleString('es-AR', { maximumFractionDigits: 1 })

/** Mapa de calor día × hora: cuánta gente entra en promedio. */
export function MapaConcurrencia({ datos }: { datos: Concurrencia }) {
  const [tabla, setTabla] = useState(false)
  const [foco, setFoco] = useState<{ dia: number; hora: number } | null>(null)

  if (datos.celdas.length === 0) return <Vacio>Todavía no hay asistencias suficientes para calcular los horarios.</Vacio>

  const valor = new Map(datos.celdas.map((c) => [`${c.diaSemana}-${c.hora}`, c.promedio]))
  const max = Math.max(...datos.celdas.map((c) => c.promedio))
  const horasConDatos = datos.celdas.map((c) => c.hora)
  const desde = Math.min(6, ...horasConDatos)
  const hasta = Math.max(22, ...horasConDatos)
  const horas = Array.from({ length: hasta - desde + 1 }, (_, i) => desde + i)
  const intensidad = (v: number) => (v <= 0 ? 0 : Math.max(12, Math.round((v / max) * 100)))
  const pico = datos.celdas.reduce((a, b) => (b.promedio > a.promedio ? b : a))

  return (
    <>
      <p className="mapa-resumen">
        Pico: <strong>{DIAS_LARGOS[pico.diaSemana]} a las {pico.hora} h</strong> ({fmt(pico.promedio)} {pico.promedio === 1 ? 'persona' : 'personas'} en promedio)
      </p>
      {!tabla ? (
        <div className="mapa-scroll">
          <div className="mapa" style={{ gridTemplateColumns: `2.6rem repeat(${horas.length}, minmax(22px, 1fr))` }} role="img" aria-label="Mapa de calor de asistencias por día y hora">
            <span />
            {horas.map((h) => (
              <span key={h} className="mapa-hora">
                {h % 2 === 0 ? h : ''}
              </span>
            ))}
            {DIAS.map((d, dia) => (
              <div key={d} className="mapa-fila">
                <span className="mapa-dia">{d}</span>
                {horas.map((h) => {
                  const v = valor.get(`${dia}-${h}`) ?? 0
                  const activo = foco?.dia === dia && foco.hora === h
                  return (
                    <span
                      key={h}
                      className={`mapa-celda ${activo ? 'activa' : ''}`}
                      style={{ ['--i' as string]: `${intensidad(v)}%` }}
                      onMouseEnter={() => setFoco({ dia, hora: h })}
                      onMouseLeave={() => setFoco(null)}
                    >
                      {activo && (
                        <span className="mapa-tooltip" role="tooltip">
                          <strong>
                            {DIAS_LARGOS[dia]} {h}:00–{h + 1}:00
                          </strong>
                          {fmt(v)} {v === 1 ? 'persona' : 'personas'} en promedio
                        </span>
                      )}
                    </span>
                  )
                })}
              </div>
            ))}
          </div>
          <div className="mapa-leyenda" aria-hidden>
            <span>Menos</span>
            {ESCALONES.map((e) => (
              <span key={e} className="mapa-celda" style={{ ['--i' as string]: `${e}%` }} />
            ))}
            <span>Más ({fmt(max)})</span>
          </div>
        </div>
      ) : (
        <div className="tabla-contenedor">
          <table className="tabla">
            <thead>
              <tr>
                <th>Día</th>
                <th>Hora</th>
                <th>Promedio de ingresos</th>
              </tr>
            </thead>
            <tbody>
              {[...datos.celdas]
                .sort((a, b) => a.diaSemana - b.diaSemana || a.hora - b.hora)
                .map((c) => (
                  <tr key={`${c.diaSemana}-${c.hora}`}>
                    <td>{DIAS_LARGOS[c.diaSemana]}</td>
                    <td>
                      {c.hora}:00–{c.hora + 1}:00
                    </td>
                    <td>{fmt(c.promedio)}</td>
                  </tr>
                ))}
            </tbody>
          </table>
        </div>
      )}
      <button type="button" className="btn btn-chico btn-texto" onClick={() => setTabla((t) => !t)}>
        {tabla ? 'Ver como mapa' : 'Ver como tabla'}
      </button>
    </>
  )
}
