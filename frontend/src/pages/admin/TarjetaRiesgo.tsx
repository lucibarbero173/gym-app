import { Link } from 'react-router'
import { intelligenceApi } from '../../api/negocio'
import { Tarjeta } from '../../components/ui'
import { useCarga } from '../../utils/useCarga'
import { BadgeRiesgo } from './Riesgo'

/** Riesgo de abandono del socio en su ficha. */
export function TarjetaRiesgo({ socioId }: { socioId: number }) {
  const { datos: r } = useCarga(() => intelligenceApi.riesgoSocio(socioId), [socioId])
  if (!r) return null

  return (
    <Tarjeta titulo="Riesgo de abandono" acciones={<Link to="/admin/riesgo" className="btn btn-chico">Ver todos</Link>}>
      <div className="riesgo-ficha">
        {/* Con puntaje 0 y un motivo, es la aclaración de por qué no se evalúa (inactivo, sin cuota reciente). */}
        {r.puntaje > 0 || r.motivos.length === 0 ? <BadgeRiesgo r={r} /> : null}
        {r.motivos.length === 0 ? (
          <p className="texto-suave">Sin señales de abandono: viene seguido y tiene la cuota al día.</p>
        ) : (
          <ul className="lista-motivos">
            {r.motivos.map((m) => (
              <li key={m}>{m}</li>
            ))}
          </ul>
        )}
      </div>
    </Tarjeta>
  )
}
