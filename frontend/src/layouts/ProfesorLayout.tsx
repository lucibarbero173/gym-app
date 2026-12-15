import { CalendarClock, Dumbbell, LayoutDashboard, Users, Wrench } from 'lucide-react'
import { useVersion } from '../auth/useAuth'
import { Shell, type ItemNav } from '../components/Shell'

const items: ItemNav[] = [
  { to: '/profesor', texto: 'Inicio', icono: LayoutDashboard, end: true },
  { to: '/profesor/alumnos', texto: 'Alumnos', icono: Users },
  { to: '/profesor/ejercicios', texto: 'Ejercicios', icono: Dumbbell },
  { to: '/profesor/horarios', texto: 'Horarios', icono: CalendarClock },
  { to: '/profesor/equipos', texto: 'Equipos', icono: Wrench },
]

export function ProfesorLayout() {
  const { usaRutinas } = useVersion()
  return <Shell items={usaRutinas ? items : items.filter((i) => i.to !== '/profesor/ejercicios')} rutaPerfil="/profesor/cuenta" />
}
