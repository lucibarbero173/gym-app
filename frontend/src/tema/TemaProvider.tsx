import { useCallback, useEffect, useMemo, useState, type ReactNode } from 'react'
import { TemaContext, type Tema } from './useTema'

const CLAVE = 'gymapp.tema'

function temaInicial(): Tema {
  // index.html ya lo calculó (guardado o preferencia del sistema) antes de pintar.
  return document.documentElement.dataset.tema === 'claro' ? 'claro' : 'oscuro'
}

export function TemaProvider({ children }: { children: ReactNode }) {
  const [tema, setTemaState] = useState<Tema>(temaInicial)

  useEffect(() => {
    document.documentElement.dataset.tema = tema
    document.querySelector('meta[name="theme-color"]')?.setAttribute('content', tema === 'oscuro' ? '#0F0606' : '#FFFFFF')
  }, [tema])

  const setTema = useCallback((t: Tema) => {
    localStorage.setItem(CLAVE, t)
    setTemaState(t)
  }, [])
  const alternar = useCallback(() => setTema(tema === 'oscuro' ? 'claro' : 'oscuro'), [tema, setTema])

  const value = useMemo(() => ({ tema, setTema, alternar }), [tema, setTema, alternar])
  return <TemaContext.Provider value={value}>{children}</TemaContext.Provider>
}
