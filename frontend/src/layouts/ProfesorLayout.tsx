import { LayoutDashboard } from 'lucide-react'
import { Shell, type ItemNav } from '../components/Shell'

const items: ItemNav[] = [{ to: '/profesor', texto: 'Inicio', icono: LayoutDashboard, end: true }]

export function ProfesorLayout() {
  return <Shell items={items} rutaPerfil="/profesor/cuenta" />
}
