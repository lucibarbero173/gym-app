import { CheckCircle2, ChevronRight, Dumbbell } from 'lucide-react'
import { Link } from 'react-router'
import { miEntrenamientoApi } from '../../api/entrenamiento'
import { useCarga } from '../../utils/useCarga'

/** Atajo al entrenamiento del día desde el inicio del socio. */
export function HoyTeToca() {
  const { datos: r } = useCarga(() => miEntrenamientoApi.rutina(), [])
  if (!r) return null
  const dia = r.dias.find((d) => d.id === r.diaSugeridoId)
  if (!dia) return null
  return (
    <Link to={dia.hechoHoy ? '/socio/rutina' : `/socio/entrenar/${dia.id}`} className="tarjeta hoy-toca">
      <span className="stat-icono">{dia.hechoHoy ? <CheckCircle2 size={20} /> : <Dumbbell size={20} />}</span>
      <span className="hoy-toca-texto">
        <span className="texto-suave">{dia.hechoHoy ? '¡Ya entrenaste hoy!' : 'Hoy te toca'}</span>
        <strong>{dia.nombre}</strong>
        <span className="texto-suave">{dia.ejercicios.length} {dia.ejercicios.length === 1 ? 'ejercicio' : 'ejercicios'}</span>
      </span>
      <ChevronRight size={20} aria-hidden />
    </Link>
  )
}
