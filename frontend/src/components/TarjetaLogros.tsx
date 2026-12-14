import { Flame, Medal } from 'lucide-react'
import { gamificacionApi } from '../api/gamificacion'
import { fecha } from '../utils/formato'
import { puntosTexto } from '../utils/gamificacion'
import { useCarga } from '../utils/useCarga'
import { Alerta, Tarjeta } from './ui'

/**
 * Racha y medallas del socio, para su ficha. El admin ve además los puntos;
 * el profesor no (solo lo que le sirve para felicitarlo).
 */
export function TarjetaLogros({ socioId, comoProfesor = false }: { socioId: number; comoProfesor?: boolean }) {
  const { datos: d, error } = useCarga(() => (comoProfesor ? gamificacionApi.deAlumno(socioId) : gamificacionApi.deSocio(socioId)), [socioId, comoProfesor])
  if (error) return <Alerta>{error}</Alerta>
  if (!d) return null
  return (
    <Tarjeta titulo="Logros">
      <dl className="datos">
        {d.saldo !== null && (
          <div className="dato">
            <dt>Puntos</dt>
            <dd>
              {puntosTexto(d.saldo)} <span className="texto-suave">· {d.puntosMes} este mes</span>
            </dd>
          </div>
        )}
        <div className="dato">
          <dt>Racha</dt>
          <dd>
            <Flame size={15} aria-hidden className={d.racha.actual > 0 ? 'icono-racha on' : 'icono-racha'} /> {d.racha.actual}{' '}
            {d.racha.actual === 1 ? 'semana' : 'semanas'} <span className="texto-suave">· mejor: {d.racha.mejor} · meta: {d.racha.metaDias} días</span>
          </dd>
        </div>
      </dl>
      {d.medallas.length === 0 ? (
        <p className="texto-suave chico">Todavía no ganó medallas.</p>
      ) : (
        <ul className="medallas-chips" aria-label="Medallas ganadas">
          {d.medallas.map((m) => (
            <li key={m.medallaId} className="chip" title={`${m.descripcion} Ganada el ${fecha(m.fecha)}.`}>
              <Medal size={13} aria-hidden /> {m.nombre}
              {m.veces > 1 && <span className="texto-suave"> ×{m.veces}</span>}
            </li>
          ))}
        </ul>
      )}
    </Tarjeta>
  )
}
