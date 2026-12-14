import { DoorOpen } from 'lucide-react'
import { StatTile } from '../../components/ui'
import { useOcupacion } from '../../utils/useOcupacion'

/** KPI en vivo: cuánta gente hay adentro (SignalR). */
export function AdentroAhoraTile() {
  const { ocupacion, conectado } = useOcupacion()
  return (
    <StatTile
      titulo="Adentro ahora"
      valor={ocupacion ? ocupacion.adentro : '—'}
      icono={DoorOpen}
      to="/admin/asistencias"
      detalle={<span className={`en-vivo ${conectado ? 'on' : ''}`}>{conectado ? 'En vivo' : 'Sin conexión'}</span>}
    />
  )
}
