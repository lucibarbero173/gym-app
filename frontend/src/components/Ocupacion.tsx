import { Users } from 'lucide-react'
import { Badge } from './ui'
import { nivelOcupacion, useOcupacion } from '../utils/useOcupacion'

/** Cuánta gente hay en el gimnasio, en vivo. */
export function OcupacionIndicador() {
  const { ocupacion, conectado } = useOcupacion()
  if (!ocupacion) return null
  const nivel = nivelOcupacion(ocupacion)
  const pct = Math.min(100, Math.round((ocupacion.adentro / Math.max(1, ocupacion.capacidad)) * 100))

  return (
    <section className="tarjeta ocupacion">
      <div className="fila-entre">
        <div className="ocupacion-titulo">
          <Users size={18} />
          <span>Ahora en el gimnasio</span>
        </div>
        <span className={`en-vivo ${conectado ? 'on' : ''}`}>{conectado ? 'En vivo' : 'Sin conexión'}</span>
      </div>
      <div className="ocupacion-cuerpo">
        <span className="ocupacion-numero">{ocupacion.adentro}</span>
        <Badge tono={nivel.tono}>{nivel.texto}</Badge>
      </div>
      <div className="barra-progreso" role="progressbar" aria-valuenow={pct} aria-valuemin={0} aria-valuemax={100} aria-label="Ocupación">
        <span style={{ width: `${pct}%` }} />
      </div>
    </section>
  )
}
