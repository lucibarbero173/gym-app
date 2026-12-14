import { createContext, useContext } from 'react'

export type Tema = 'claro' | 'oscuro'

export interface TemaContextValue {
  tema: Tema
  setTema: (t: Tema) => void
  alternar: () => void
}

export const TemaContext = createContext<TemaContextValue | null>(null)

export function useTema() {
  const ctx = useContext(TemaContext)
  if (!ctx) throw new Error('useTema debe usarse dentro de TemaProvider')
  return ctx
}
