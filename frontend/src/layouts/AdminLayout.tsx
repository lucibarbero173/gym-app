import { CalendarClock, HeartPulse, History, Receipt, CalendarRange, DoorOpen, Dumbbell, GraduationCap, LayoutDashboard, ScanLine, Tags, Trophy, Users, Wallet, Wrench } from 'lucide-react'
import { useVersion } from '../auth/useAuth'
import { Shell, type ItemNav } from '../components/Shell'

const items: ItemNav[] = [
  { to: '/admin', texto: 'Intelligence', icono: LayoutDashboard, end: true },
  { to: '/admin/socios', texto: 'Socios', icono: Users },
  { to: '/admin/cuotas', texto: 'Cuotas', icono: CalendarClock },
  { to: '/admin/pagos', texto: 'Pagos', icono: Wallet },
  { to: '/admin/gastos', texto: 'Gastos', icono: Receipt },
  { to: '/admin/riesgo', texto: 'Riesgo', icono: HeartPulse },
  { to: '/admin/gamificacion', texto: 'Gamificación', icono: Trophy },
  { to: '/admin/asistencias', texto: 'Asistencias', icono: DoorOpen },
  { to: '/admin/profesores', texto: 'Profesores', icono: GraduationCap },
  { to: '/admin/horarios', texto: 'Horarios', icono: CalendarRange },
  { to: '/admin/ejercicios', texto: 'Ejercicios', icono: Dumbbell },
  { to: '/admin/equipamiento', texto: 'Equipamiento', icono: Wrench },
  { to: '/admin/planes', texto: 'Planes', icono: Tags },
  { to: '/admin/dispositivos', texto: 'Dispositivos', icono: ScanLine },
  { to: '/admin/historial', texto: 'Historial', icono: History },
]

export function AdminLayout() {
  const { usaRutinas } = useVersion()
  return <Shell items={usaRutinas ? items : items.filter((i) => i.to !== '/admin/ejercicios')} rutaPerfil="/admin/cuenta" />
}
