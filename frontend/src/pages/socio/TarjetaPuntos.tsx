import { ChevronRight, Flame, Medal, Trophy } from 'lucide-react'
import { Link } from 'react-router'
import { misLogrosApi } from '../../api/gamificacion'
import { useCarga } from '../../utils/useCarga'
import { unidad } from '../../utils/gamificacion'

/** Resumen de puntos, racha, puesto y la próxima medalla en el inicio del socio. Lleva a Logros. */
export function TarjetaPuntos() {
  const { datos: r } = useCarga(() => misLogrosApi.resumen(), [])
  if (!r) return null
  const proxima = r.proximaMedalla
  const pct = proxima ? Math.round((proxima.progreso / proxima.umbral) * 100) : 0

  return (
    <Link to="/socio/logros" className="tarjeta tarjeta-puntos" aria-label="Ver mis logros">
      <div className="puntos-fila">
        <div className="puntos-dato">
          <span className="puntos-valor">{r.saldo.toLocaleString('es-AR')}</span>
          <span className="texto-suave chico">puntos · {r.puntosMes} este mes</span>
        </div>
        <div className="puntos-dato">
          <span className="puntos-valor">
            <Flame size={20} aria-hidden className={r.racha.actual > 0 ? 'icono-racha on' : 'icono-racha'} /> {r.racha.actual}
          </span>
          <span className="texto-suave chico">{r.racha.actual === 1 ? 'semana seguida' : 'semanas seguidas'}</span>
        </div>
        <div className="puntos-dato">
          <span className="puntos-valor">
            <Trophy size={20} aria-hidden /> {r.ocultoEnRanking || r.puestoRanking === null ? '–' : `${r.puestoRanking}º`}
          </span>
          <span className="texto-suave chico">{r.ocultoEnRanking ? 'no aparecés en el ranking' : 'en el ranking del mes'}</span>
        </div>
        <ChevronRight size={20} aria-hidden className="puntos-flecha" />
      </div>
      {proxima && (
        <div className="puntos-proxima">
          <div className="fila-entre">
            <span>
              <Medal size={15} aria-hidden /> Próxima medalla: <strong>{proxima.nombre}</strong>
            </span>
            <span className="texto-suave chico">
              {proxima.progreso} de {proxima.umbral}
            </span>
          </div>
          <div className="barra-progreso" role="progressbar" aria-label={`Avance hacia ${proxima.nombre}`} aria-valuemin={0} aria-valuemax={proxima.umbral} aria-valuenow={proxima.progreso}>
            <span style={{ width: `${pct}%` }} />
          </div>
        </div>
      )}
      {r.racha.diasEstaSemana < r.racha.metaDias && (
        <p className="texto-suave chico puntos-semana-texto">
          Esta semana: {unidad(r.racha.diasEstaSemana, ['día', 'días'])} de {r.racha.metaDias} para sumar a la racha.
        </p>
      )}
    </Link>
  )
}
