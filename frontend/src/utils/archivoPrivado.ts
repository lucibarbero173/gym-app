import { useEffect, useState } from 'react'
import { api } from '../api/client'
import { mensajeError } from './useCarga'

interface Estado {
  ruta: string | null
  url: string | null
  error: string | null
}

/**
 * Baja un archivo privado con la sesión del usuario y devuelve una URL local (blob:) para mostrarlo.
 * La URL se libera al desmontar o al cambiar de archivo.
 */
export function useArchivoPrivado(ruta: string | null) {
  const [estado, setEstado] = useState<Estado>({ ruta: null, url: null, error: null })

  useEffect(() => {
    if (!ruta) return
    let vigente = true
    let url: string | null = null
    api
      .blob(ruta)
      .then((blob) => {
        if (!vigente) return
        url = URL.createObjectURL(blob)
        setEstado({ ruta, url, error: null })
      })
      .catch((e) => vigente && setEstado({ ruta, url: null, error: mensajeError(e) }))
    return () => {
      vigente = false
      if (url) URL.revokeObjectURL(url)
    }
  }, [ruta])

  // Mientras llega el archivo nuevo no se muestra el anterior.
  const actual = estado.ruta === ruta
  return { url: actual ? estado.url : null, error: actual ? estado.error : null, cargando: !!ruta && !actual }
}

/**
 * Abre un archivo privado (por ejemplo un certificado en PDF) en otra pestaña.
 * La pestaña se abre antes de pedir el archivo para que el navegador no la bloquee como ventana emergente.
 */
export async function abrirArchivoPrivado(ruta: string) {
  const ventana = window.open('', '_blank')
  try {
    const blob = await api.blob(ruta)
    const url = URL.createObjectURL(blob)
    if (ventana) ventana.location.href = url
    else window.location.href = url
    setTimeout(() => URL.revokeObjectURL(url), 60_000)
  } catch (e) {
    ventana?.close()
    throw new Error(mensajeError(e))
  }
}
