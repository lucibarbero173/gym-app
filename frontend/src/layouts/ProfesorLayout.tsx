import { CalendarClock, Dumbbell, LayoutDashboard, Users, Wrench } from 'lucide-react'
import { Shell, type ItemNav } from '../components/Shell'

const items: ItemNav[] = [
  { to: '/profesor', texto: 'Inicio', icono: LayoutDashboard, end: true },
  { to: '/profesor/alumnos', texto: 'Alumnos', icono: Users },
  { to: '/profesor/ejercicios', texto: 'Ejercicios', icono: Dumbbell },
  { to: '/profesor/horarios', texto: 'Horarios', icono: CalendarClock },
  { to: '/profesor/equipos', texto: 'Equipos', icono: Wrench },
]

export function ProfesorLayout() {
  return <Shell items={items} rutaPerfil="/profesor/cuenta" />
}
