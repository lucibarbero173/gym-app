import { useState } from 'react'
import type { Sesion } from '../../api/tipos'
import { Vacio } from '../../components/ui'
import { fecha, kg, textoSegundos } from '../../utils/formato'

/** Entrenamientos registrados, con el detalle de series desplegable. */
export function SesionesLista({ sesiones }: { sesiones: Sesion[] }) {
  const [abierta, setAbierta] = useState<number | null>(null)
  if (sesiones.length === 0) return <Vacio>Todavía no registró entrenamientos.</Vacio>
  return (
    <ul className="lista-sesiones">
      {sesiones.map((s) => (
        <li key={s.id}>
          <button type="button" className="sesion-fila" aria-expanded={abierta === s.id} onClick={() => setAbierta(abierta === s.id ? null : s.id)}>
            <span>
              <strong>{fecha(s.fecha)}</strong> · {s.dia}
            </span>
            <span className="texto-suave">{s.ejercicios.length} {s.ejercicios.length === 1 ? 'ejercicio' : 'ejercicios'}</span>
          </button>
          {abierta === s.id && (
            <div className="sesion-detalle">
              {s.comentario && <p className="texto-suave">“{s.comentario}”</p>}
              <table className="tabla tabla-compacta">
                <tbody>
                  {s.ejercicios.map((e) => (
                    <tr key={e.ejercicioId}>
                      <td>{e.ejercicio}</td>
                      <td>
                        {e.series
                          .map((x) => (x.segundos !== null ? textoSegundos(x.segundos) : `${x.repeticiones ?? '—'}`) + (x.peso ? ` × ${kg(x.peso)}` : ''))
                          .join(' · ')}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </li>
      ))}
    </ul>
  )
}
