import { House, UserRound, Wallet } from 'lucide-react'
import { Shell, type ItemNav } from '../components/Shell'

const items: ItemNav[] = [
  { to: '/socio', texto: 'Inicio', icono: House, end: true },
  { to: '/socio/pagos', texto: 'Mis pagos', icono: Wallet },
  { to: '/socio/datos', texto: 'Mis datos', icono: UserRound },
]

/** En el celular, navegación abajo; en pantallas grandes, barra lateral. */
export function SocioLayout() {
  return <Shell items={items} rutaPerfil="/socio/datos" navInferior />
}
