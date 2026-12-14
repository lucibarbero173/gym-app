import { CalendarDays, Flame, ShieldCheck, Scale } from 'lucide-react'
import type { DashboardSocio } from '../../api/tipos'
import { StatTile, Tarjeta } from '../../components/ui'
import { diferencia, duracion, fecha, fechaCorta, kg, textoApto, textoCertificado } from '../../utils/formato'
import { Link } from 'react-router'
import { useState } from 'react'

const DIAS = ['L', 'M', 'M', 'J', 'V', 'S', 'D']

/** Resumen del mes del socio: días entrenados, calorías estimadas, peso y apto físico. */
export function EsteMes({ d }: { d: DashboardSocio }) {
  // La fecha se toma una vez al montar (no en cada render).
  const [hoy] = useState(() => new Date())
  const mes = hoy.toLocaleDateString('es-AR', { month: 'long' })
  const comparacion = d.diasEntrenadosMes - d.diasEntrenadosMesAnterior

  return (
    <Tarjeta titulo={`Tu ${mes}`} acciones={<Link to="/socio/evolucion" className="link-chico">Ver evolución</Link>} className="este-mes">
      <div className="grilla-stats grilla-stats-socio">
        <StatTile
          titulo="Días entrenados"
          valor={d.diasEntrenadosMes}
          icono={CalendarDays}
          detalle={
            d.diasEntrenadosMesAnterior === 0 && d.diasEntrenadosMes === 0
              ? 'Todavía no viniste este mes'
              : comparacion === 0
                ? 'Igual que el mes pasado a esta altura'
                : `${comparacion > 0 ? comparacion + ' más' : -comparacion + ' menos'} que el mes pasado a esta altura`
          }
        />
        <StatTile
          titulo="Calorías estimadas"
          valor={<>≈ {d.caloriasEstimadas.toLocaleString('es-AR')} <small>kcal</small></>}
          icono={Flame}
          detalle={
            d.minutosMes === 0
              ? 'Se calculan con el tiempo de tus visitas'
              : `Estimación · ${duracion(d.minutosMes)} en el gimnasio${d.caloriasConPesoReferencia ? ' · con un peso de referencia' : ''}`
          }
        />
        <StatTile
          titulo="Peso"
          valor={d.peso ? kg(d.peso.actual) : '—'}
          icono={Scale}
          to="/socio/evolucion"
          detalle={
            !d.peso
              ? 'Cargalo en Evolución'
              : d.peso.diferencia !== null
                ? `${diferencia(d.peso.diferencia)} kg desde el ${fechaCorta(d.peso.comparadoCon!)}`
                : `Cargado el ${fechaCorta(d.peso.fecha)}`
          }
        />
        <StatTile
          titulo="Apto físico"
          valor={textoApto[d.apto.situacion]}
          icono={ShieldCheck}
          tono={d.apto.situacion === 'Vencido' ? 'error' : d.apto.situacion === 'PorVencer' || d.apto.situacion === 'SinCargar' ? 'aviso' : undefined}
          to="/socio/evolucion?tab=apto"
          detalle={
            d.apto.vencimiento
              ? `Vence el ${fecha(d.apto.vencimiento)}${d.apto.pendiente ? ' · hay uno nuevo en revisión' : ''}`
              : d.apto.pendiente
                ? textoCertificado.Pendiente
                : 'Subí tu certificado'
          }
        />
      </div>
      <Calendario dias={d.diasDelMes} hoy={hoy} />
      <p className="nota-estimacion">Las calorías son una estimación (MET × peso × horas en el gimnasio), no una medición.</p>
    </Tarjeta>
  )
}

/** Mini calendario del mes con los días entrenados marcados. */
function Calendario({ dias, hoy }: { dias: string[]; hoy: Date }) {
  const anio = hoy.getFullYear()
  const mes = hoy.getMonth()
  const cantidad = new Date(anio, mes + 1, 0).getDate()
  const offset = (new Date(anio, mes, 1).getDay() + 6) % 7 // lunes = 0
  const entrenados = new Set(dias.map((d) => Number(d.slice(8, 10))))
  const descripcion =
    dias.length === 0
      ? 'Todavía no entrenaste este mes.'
      : `Entrenaste ${dias.length} ${dias.length === 1 ? 'día' : 'días'} este mes: ${[...entrenados].sort((a, b) => a - b).join(', ')}.`

  return (
    <div className="calendario" role="img" aria-label={descripcion}>
      {DIAS.map((d, i) => (
        <span key={i} className="calendario-cabecera" aria-hidden>
          {d}
        </span>
      ))}
      {Array.from({ length: offset }, (_, i) => (
        <span key={`v${i}`} aria-hidden />
      ))}
      {Array.from({ length: cantidad }, (_, i) => {
        const dia = i + 1
        const clases = ['calendario-dia', entrenados.has(dia) && 'entrenado', dia === hoy.getDate() && 'hoy', dia > hoy.getDate() && 'futuro']
        return (
          <span key={dia} className={clases.filter(Boolean).join(' ')} aria-hidden>
            {dia}
          </span>
        )
      })}
    </div>
  )
}
