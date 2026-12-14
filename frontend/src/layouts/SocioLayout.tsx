import { CalendarCheck, House, QrCode, UserRound, Wallet } from 'lucide-react'
import { Shell, type ItemNav } from '../components/Shell'

const items: ItemNav[] = [
  { to: '/socio', texto: 'Inicio', icono: House, end: true },
  { to: '/socio/asistencias', texto: 'Asistencias', icono: CalendarCheck },
  { to: '/socio/qr', texto: 'Mi QR', icono: QrCode, destacado: true },
  { to: '/socio/pagos', texto: 'Pagos', icono: Wallet },
  { to: '/socio/datos', texto: 'Perfil', icono: UserRound },
]

/** En el celular, navegación abajo; en pantallas grandes, barra lateral. */
export function SocioLayout() {
  return <Shell items={items} rutaPerfil="/socio/datos" navInferior />
}
