import { CalendarClock, LayoutDashboard, Tags, Users, Wallet } from 'lucide-react'
import { Shell, type ItemNav } from '../components/Shell'

const items: ItemNav[] = [
  { to: '/admin', texto: 'Dashboard', icono: LayoutDashboard, end: true },
  { to: '/admin/socios', texto: 'Socios', icono: Users },
  { to: '/admin/cuotas', texto: 'Cuotas', icono: CalendarClock },
  { to: '/admin/pagos', texto: 'Pagos', icono: Wallet },
  { to: '/admin/planes', texto: 'Planes', icono: Tags },
]

export function AdminLayout() {
  return <Shell items={items} rutaPerfil="/admin/cuenta" />
}
