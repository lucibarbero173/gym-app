import { lazy, type ComponentType } from 'react'

/** React.lazy para módulos con export con nombre: perezoso(() => import('./Pagina'), 'Pagina'). */
export function perezoso<M extends Record<string, unknown>>(cargar: () => Promise<M>, nombre: keyof M & string) {
  return lazy(async () => ({ default: (await cargar())[nombre] as ComponentType }))
}
