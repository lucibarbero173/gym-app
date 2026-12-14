import { lazy, Suspense, useState } from 'react'
import type { ProgresoEjercicio } from '../api/tipos'
import { kg } from '../utils/formato'
import { Cargando, Vacio } from './ui'

const GraficoLinea = lazy(() => import('./Graficos').then((m) => ({ default: m.GraficoLinea })))

const fechaCorta = (iso: string) => {
  const [, m, d] = iso.split('-')
  return `${d}/${m}`
}

/**
 * Evolución de un ejercicio a elegir: peso máximo por sesión (o repeticiones totales si se hace sin peso).
 * Solo lista los ejercicios que ya tienen registros.
 */
export function ProgresoEjercicios({ progreso }: { progreso: ProgresoEjercicio[] }) {
  const conDatos = progreso.filter((p) => p.puntos.length > 0)
  const [elegido, setElegido] = useState<number | null>(null)
  if (conDatos.length === 0) return <Vacio>Cuando haya entrenamientos registrados, acá se ve cómo evoluciona cada ejercicio.</Vacio>

  const actual = conDatos.find((p) => p.ejercicioId === elegido) ?? conDatos[0]
  const conPeso = actual.puntos.some((p) => p.pesoMaximo)
  const datos = actual.puntos.map((p) => ({ etiqueta: fechaCorta(p.fecha), valor: conPeso ? (p.pesoMaximo ?? 0) : p.repeticionesTotales }))
  const primero = actual.puntos[0]
  const ultimo = actual.puntos.at(-1)!
  const diferencia = conPeso ? (ultimo.pesoMaximo ?? 0) - (primero.pesoMaximo ?? 0) : 0

  return (
    <div className="progreso">
      <div className="fila-entre progreso-cabecera">
        <select value={actual.ejercicioId} onChange={(e) => setElegido(Number(e.target.value))} aria-label="Ejercicio">
          {conDatos.map((p) => (
            <option key={p.ejercicioId} value={p.ejercicioId}>
              {p.ejercicio}
            </option>
          ))}
        </select>
        <span className="texto-suave">
          {actual.puntos.length} {actual.puntos.length === 1 ? 'sesión' : 'sesiones'}
          {conPeso && actual.puntos.length > 1 && (
            <>
              {' · '}
              {diferencia === 0 ? (
                <>mismo peso desde el {fechaCorta(primero.fecha)}</>
              ) : (
                <>
                  <strong className={diferencia > 0 ? 'texto-ok' : undefined}>
                    {diferencia > 0 ? '+' : ''}
                    {kg(diferencia)}
                  </strong>{' '}
                  desde el {fechaCorta(primero.fecha)}
                </>
              )}
            </>
          )}
        </span>
      </div>
      <h3>{conPeso ? 'Peso máximo por sesión' : 'Repeticiones totales por sesión'}</h3>
      <Suspense fallback={<Cargando />}>
        <GraficoLinea
          datos={datos}
          columna={conPeso ? 'Peso máximo' : 'Repeticiones'}
          eje="Fecha"
          decimales={conPeso}
          formato={(v) => (conPeso ? kg(v) : `${v} reps`)}
        />
      </Suspense>
    </div>
  )
}
