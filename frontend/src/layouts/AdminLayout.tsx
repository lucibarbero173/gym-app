import { CalendarClock, History, CalendarRange, DoorOpen, Dumbbell, GraduationCap, LayoutDashboard, ScanLine, Tags, Users, Wallet } from 'lucide-react'
import { Shell, type ItemNav } from '../components/Shell'

const items: ItemNav[] = [
  { to: '/admin', texto: 'Dashboard', icono: LayoutDashboard, end: true },
  { to: '/admin/socios', texto: 'Socios', icono: Users },
  { to: '/admin/cuotas', texto: 'Cuotas', icono: CalendarClock },
  { to: '/admin/pagos', texto: 'Pagos', icono: Wallet },
  { to: '/admin/asistencias', texto: 'Asistencias', icono: DoorOpen },
  { to: '/admin/profesores', texto: 'Profesores', icono: GraduationCap },
  { to: '/admin/horarios', texto: 'Horarios', icono: CalendarRange },
  { to: '/admin/ejercicios', texto: 'Ejercicios', icono: Dumbbell },
  { to: '/admin/planes', texto: 'Planes', icono: Tags },
  { to: '/admin/dispositivos', texto: 'Dispositivos', icono: ScanLine },
  { to: '/admin/historial', texto: 'Historial', icono: History },
]

export function AdminLayout() {
  return <Shell items={items} rutaPerfil="/admin/cuenta" />
}
