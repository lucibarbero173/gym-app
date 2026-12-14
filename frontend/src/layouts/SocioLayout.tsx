import { Activity, CalendarCheck, ClipboardList, House, QrCode, Trophy, Wallet } from 'lucide-react'
import { Shell, type ItemNav } from '../components/Shell'
import type { ItemMenu } from '../components/UserMenu'

const items: ItemNav[] = [
  { to: '/socio', texto: 'Inicio', icono: House, end: true },
  { to: '/socio/rutina', texto: 'Rutina', icono: ClipboardList },
  { to: '/socio/qr', texto: 'Mi QR', icono: QrCode, destacado: true },
  { to: '/socio/evolucion', texto: 'Evolución', icono: Activity },
  { to: '/socio/logros', texto: 'Logros', icono: Trophy },
]

const menuExtra: ItemMenu[] = [
  { to: '/socio/asistencias', texto: 'Mis asistencias', icono: CalendarCheck },
  { to: '/socio/pagos', texto: 'Mis pagos', icono: Wallet },
]

/** En el celular, navegación abajo; en pantallas grandes, barra lateral. */
export function SocioLayout() {
  return <Shell items={items} rutaPerfil="/socio/datos" navInferior menuExtra={menuExtra} />
}
